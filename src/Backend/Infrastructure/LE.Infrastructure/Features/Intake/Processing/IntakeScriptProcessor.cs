using System.Security.Cryptography;
using Azure;
using LE.Application.Contracts.Interfaces.Common;
using LE.Application.Features.AcademicRegistry.Offerings;
using LE.Application.Features.Assessment.Booklets.Contracts;
using LE.Application.Features.Assessment.Intake;
using LE.Application.Features.ControlPlane.Billing;
using LE.Application.Features.Intake.Common;
using LE.Application.Features.Intake.Contracts;
using LE.Application.Features.Intake.Matching;
using LE.Domain.Features.Intake.Batches.Entities;
using LE.Domain.Features.Intake.Batches.Enums;
using LE.Domain.Features.Intake.Contracts;
using LE.Domain.Features.Intake.Scripts.Entities;
using LE.Domain.Features.Intake.Scripts.Enums;
using LE.Domain.Shared.Contracts.Common;
using LE.Infrastructure.Configuration;
using LE.Infrastructure.Features.Intake.Reading;
using LE.SharedKernel.Features.AcademicRegistry.Rosters.Dtos;
using LE.SharedKernel.Features.Intake;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace LE.Infrastructure.Features.Intake.Processing;

/// <summary>
/// Leases due scripts per workspace and runs each through scan, match and extract, following the KYC safety
/// worker's durable lease and retry pattern. A script is never read before its exact stored bytes scan clean.
/// Dependency failures retry with backoff; when retries run out the script is queued as ExtractionFailed.
/// </summary>
internal sealed partial class IntakeScriptProcessor(
    IServiceScopeFactory scopes,
    IOptions<IntakeSettings> options,
    IOptions<IntakeScriptSettings> scriptOptions,
    ScriptPdfReader reader,
    TimeProvider clock,
    ILogger<IntakeScriptProcessor> logger) : IIntakeScriptProcessor
{
    public async Task<int> ProcessDueAsync(CancellationToken cancellationToken)
    {
        IReadOnlyList<Guid> tenants;

        var directoryScope = scopes.CreateAsyncScope();

        await using (directoryScope.ConfigureAwait(false))
        {
            tenants = await directoryScope.ServiceProvider.GetRequiredService<IModuleTenantDirectory>()
                .GetActiveTenantsAsync(IntakeAccess.ModuleKey, cancellationToken).ConfigureAwait(false);
        }

        var advanced = 0;

        foreach (var tenant in tenants)
        {
            advanced += await ProcessTenantAsync(tenant, cancellationToken).ConfigureAwait(false);
        }

        return advanced;
    }

    public async Task<int> ProcessTenantAsync(Guid tenantId, CancellationToken cancellationToken)
    {
        var settings = options.Value.Processing;
        List<Guid> ids;

        var listScope = CreateScope(tenantId);

        await using (listScope.ConfigureAwait(false))
        {
            var unit = listScope.ServiceProvider.GetRequiredService<IIntakeUnitOfWork>();
            var now = clock.GetUtcNow();
            ids = await unit.Scripts.ListAsync(query => query
                .Where(script => (script.Status == ScriptStatus.Uploaded || script.Status == ScriptStatus.Scanned || script.Status == ScriptStatus.Matched)
                    && script.NextAttemptAt != null && script.NextAttemptAt <= now
                    && (script.LeaseUntil == null || script.LeaseUntil <= now))
                .OrderBy(script => script.NextAttemptAt).ThenBy(script => script.Id)
                .Take(settings.BatchSize)
                .Select(script => script.Id), cancellationToken).ConfigureAwait(false);
        }

        var advanced = 0;

        foreach (var id in ids)
        {
            if (await ProcessScriptAsync(tenantId, id, cancellationToken).ConfigureAwait(false))
            {
                advanced++;
            }
        }

        return advanced;
    }

    private async Task<bool> ProcessScriptAsync(Guid tenantId, Guid scriptId, CancellationToken cancellationToken)
    {
        var settings = options.Value.Processing;
        var scope = CreateScope(tenantId);
        await using var scopeLifetime = scope.ConfigureAwait(false);
        var services = scope.ServiceProvider;
        var unit = services.GetRequiredService<IIntakeUnitOfWork>();

        try
        {
            var script = await unit.Scripts.LoadAsync(scriptId, cancellationToken).ConfigureAwait(false);

            if (script is null)
            {
                return false;
            }

            var leaseId = Guid.CreateVersion7();

            if (!script.TryBeginProcessing(leaseId, clock.GetUtcNow(), TimeSpan.FromSeconds(settings.LeaseSeconds), settings.MaxAttempts))
            {
                if (script.FailExhausted(clock.GetUtcNow(), settings.MaxAttempts))
                {
                    await IntakeBatchProgress.RefreshAsync(unit, script, clock.GetUtcNow(), cancellationToken).ConfigureAwait(false);
                    await unit.CompleteAsync(cancellationToken).ConfigureAwait(false);
                    return true;
                }

                return false;
            }

            // Persisting the lease fences other workers before any slow work starts.
            await unit.CompleteAsync(cancellationToken).ConfigureAwait(false);
            services.GetRequiredService<IUsageMeter>().Begin(new UsageSource(tenantId, UsageSources.IntakeScript, script.Id, leaseId));
            var batch = await unit.Batches.LoadAsync(script.BatchId, cancellationToken).ConfigureAwait(false)
                ?? throw new InvalidOperationException("The script's batch is missing.");

            try
            {
                await RunAsync(services, tenantId, batch, script, leaseId, cancellationToken).ConfigureAwait(false);
            }
            catch (InvalidDataException exception)
            {
                LogUnreadable(logger, scriptId, exception);
                script.RaiseProblem(leaseId, IntakeExceptionKind.ExtractionFailed, "The PDF could not be read.", clock.GetUtcNow());
            }
            catch (Exception exception) when (exception is not OperationCanceledException && exception is not DbUpdateException)
            {
                LogRetry(logger, scriptId, script.Attempts, exception);
                var now = clock.GetUtcNow();
                DateTimeOffset? retryAt = script.Attempts < settings.MaxAttempts
                    ? now.AddSeconds(Math.Min(900, 30 * Math.Pow(2, script.Attempts - 1)))
                    : null;

                script.Retry(leaseId, now, retryAt, Describe(exception));
            }

            await IntakeBatchProgress.RefreshAsync(unit, script, clock.GetUtcNow(), cancellationToken).ConfigureAwait(false);
            await unit.CompleteAsync(cancellationToken).ConfigureAwait(false);
            await unit.PublishCommittedEventsAsync(cancellationToken).ConfigureAwait(false);
            return true;
        }
        catch (DbUpdateConcurrencyException exception)
        {
            // Another worker, a person resolving the script, or a deletion owns the newer revision.
            LogConflict(logger, scriptId, exception);
            return false;
        }
    }

    private async Task RunAsync(IServiceProvider services, Guid tenantId, IntakeBatch batch, Script script, Guid leaseId, CancellationToken cancellationToken)
    {
        var storage = services.GetRequiredService<IIntakeScriptStorage>();
        var pdf = await LoadOriginalAsync(storage, script, cancellationToken).ConfigureAwait(false);

        if (pdf is null)
        {
            script.RaiseProblem(leaseId, IntakeExceptionKind.ExtractionFailed, "The stored original is missing or has changed.", clock.GetUtcNow());
            return;
        }

        if (script.Status == ScriptStatus.Uploaded)
        {
            using var content = new MemoryStream(pdf, writable: false);
            var scan = await services.GetRequiredService<IFileScanner>().ScanAsync(content, scriptOptions.Value.MaxFileBytes, cancellationToken)
                .ConfigureAwait(false);

            switch (scan.Verdict)
            {
                case FileScanVerdict.Clean:
                    script.RecordScanClean(leaseId, scan.Engine, clock.GetUtcNow());
                    break;
                case FileScanVerdict.Unsafe:
                case FileScanVerdict.Blocked:
                    LogUnsafe(logger, script.Id, scan.ReasonCode);
                    script.RecordUnsafe(leaseId, "The file failed the safety scan and stays quarantined.", clock.GetUtcNow());
                    return;
                default:
                    throw new IOException("The safety scanner is unavailable.");
            }
        }

        IReadOnlyList<ScriptPdfPage>? pages = null;

        if (script.Status == ScriptStatus.Scanned)
        {
            pages = Render(pdf);
            await MatchAsync(services, storage, tenantId, batch, script, leaseId, pages, cancellationToken).ConfigureAwait(false);
        }

        if (script.Status == ScriptStatus.Matched)
        {
            await ExtractAsync(services, batch, script, leaseId, pdf, pages ?? Render(pdf), cancellationToken).ConfigureAwait(false);
        }
    }

    private async Task MatchAsync(
        IServiceProvider services,
        IIntakeScriptStorage storage,
        Guid tenantId,
        IntakeBatch batch,
        Script script,
        Guid leaseId,
        IReadOnlyList<ScriptPdfPage> pages,
        CancellationToken cancellationToken)
    {
        var keys = new Dictionary<int, string>();

        foreach (var page in pages)
        {
            var key = IntakeStorageKeys.PageImage(tenantId, batch.Id, script.Id, page.PageNumber);
            using var image = new MemoryStream(page.Png, writable: false);
            await storage.SaveAsync(key, image, "image/png", cancellationToken).ConfigureAwait(false);
            keys[page.PageNumber] = key;
        }

        var signer = services.GetRequiredService<IBookletQrSigner>();
        var qr = QrConsistencyRules.Evaluate(signer, pages.Select(page => new QrPageRead(page.PageNumber, page.QrText)).ToList(),
            IntakeStorageKeys.TenantShort(tenantId), batch.ExamId, batch.SchemeVersion);

        script.RecordPages(leaseId, qr.Pages.Select(page => page with { ImageKey = keys.GetValueOrDefault(page.PageNumber) }).ToList());

        var sender = services.GetRequiredService<ISender>();
        var roster = (await sender.Send(new GetOfferingRosterQuery(batch.CourseOfferingId), cancellationToken).ConfigureAwait(false)).Data ?? [];
        var now = clock.GetUtcNow();

        if (script.SubmittedByStudentId is { } uploader)
        {
            MatchAccount(script, leaseId, uploader, qr, roster, now);
            return;
        }

        if (script.ClaimedRegistrationNumber is { } claimed)
        {
            var named = roster.FirstOrDefault(item => string.Equals(item.RegistrationNumber.Trim(), claimed, StringComparison.OrdinalIgnoreCase));

            if (named is null)
            {
                script.RaiseProblem(leaseId, IntakeExceptionKind.UnknownStudent, $"No student on the offering's roster has registration number {claimed}.", now);
                return;
            }

            await MatchStudentAsync(services, script, leaseId, named.StudentId, named.RegistrationNumber, MatchMethod.ManualRegNo, cancellationToken)
                .ConfigureAwait(false);

            return;
        }

        if (batch.PaperKind == PaperKind.PlainPaper)
        {
            script.RaiseProblem(leaseId, IntakeExceptionKind.UnknownStudent, "Plain-paper scripts carry no QR code. Choose the student.", now);
            return;
        }

        if (!qr.IsMatch)
        {
            script.RaiseProblem(leaseId, qr.Problem ?? IntakeExceptionKind.UnreadableQr, qr.Detail, now);
            return;
        }

        var student = roster.FirstOrDefault(item => item.StudentId == qr.StudentId);

        if (student is null)
        {
            script.RecordProvisionalStudent(leaseId, qr.StudentId!.Value, null, MatchMethod.Qr, IntakeExceptionKind.NotOnRoster,
                "The booklet's student is not on the offering's active roster.", now);

            return;
        }

        await MatchStudentAsync(services, script, leaseId, student.StudentId, student.RegistrationNumber, MatchMethod.Qr, cancellationToken).ConfigureAwait(false);
    }

    /// <summary>
    /// A student's own upload: the signed-in account names the student. A booklet QR is optional (plain paper is
    /// fine), but when the pages carry one it must name the same student and exam; anything else is a QrMismatch
    /// for the lecturer. Earlier uploads from the student were already superseded, so there is no duplicate check.
    /// </summary>
    private static void MatchAccount(
        Script script,
        Guid leaseId,
        Guid studentId,
        QrMatchResult qr,
        IReadOnlyList<RosterStudentResponse> roster,
        DateTimeOffset now)
    {
        var student = roster.FirstOrDefault(item => item.StudentId == studentId);

        if (student is null)
        {
            script.RecordProvisionalStudent(leaseId, studentId, null, MatchMethod.Account, IntakeExceptionKind.NotOnRoster,
                "The uploading student is no longer on the offering's active roster.", now);

            return;
        }

        if (qr.IsMatch && qr.StudentId != studentId)
        {
            script.RaiseProblem(leaseId, IntakeExceptionKind.QrMismatch,
                $"The booklet's QR names a different student than the account of {student.RegistrationNumber} that uploaded it.", now);

            return;
        }

        if (!qr.IsMatch && qr.Problem is { } problem && problem != IntakeExceptionKind.UnreadableQr)
        {
            script.RaiseProblem(leaseId, IntakeExceptionKind.QrMismatch, qr.Detail, now);
            return;
        }

        script.Match(leaseId, student.StudentId, student.RegistrationNumber, MatchMethod.Account, now);
    }

    private async Task MatchStudentAsync(
        IServiceProvider services,
        Script script,
        Guid leaseId,
        Guid studentId,
        string registrationNumber,
        MatchMethod method,
        CancellationToken cancellationToken)
    {
        var unit = services.GetRequiredService<IIntakeUnitOfWork>();
        var duplicate = await unit.Scripts.AnyAsync(item => item.BatchId == script.BatchId && item.Id != script.Id && item.StudentId == studentId
            && item.Status != ScriptStatus.Excluded && item.Status != ScriptStatus.Superseded, cancellationToken).ConfigureAwait(false);

        if (duplicate)
        {
            script.RecordProvisionalStudent(leaseId, studentId, registrationNumber, method, IntakeExceptionKind.DuplicateStudent,
                $"Another script in this batch is already matched to {registrationNumber}.", clock.GetUtcNow());

            return;
        }

        script.Match(leaseId, studentId, registrationNumber, method, clock.GetUtcNow());
    }

    private async Task ExtractAsync(
        IServiceProvider services,
        IntakeBatch batch,
        Script script,
        Guid leaseId,
        byte[] pdf,
        IReadOnlyList<ScriptPdfPage> pages,
        CancellationToken cancellationToken)
    {
        var extraction = options.Value.Extraction;
        var now = clock.GetUtcNow();

        if (script.PageCount > extraction.MaxPagesPerScript)
        {
            script.RaiseProblem(leaseId, IntakeExceptionKind.ExtractionFailed,
                $"The script has {script.PageCount} pages; extraction is limited to {extraction.MaxPagesPerScript}.", now);

            return;
        }

        var unit = services.GetRequiredService<IIntakeUnitOfWork>();
        var used = (await unit.Scripts.ListAsync(query => query.Where(item => item.BatchId == batch.Id && item.Id != script.Id && item.ExtractedAt != null)
            .Select(item => item.PageCount), cancellationToken).ConfigureAwait(false)).Sum();

        if (used + script.PageCount > extraction.MaxPagesPerBatch)
        {
            script.RaiseProblem(leaseId, IntakeExceptionKind.ExtractionFailed,
                $"The batch has reached its extraction limit of {extraction.MaxPagesPerBatch} pages.", now);

            return;
        }

        var exam = (await services.GetRequiredService<ISender>().Send(new GetPublishedExamForIntakeQuery(batch.ExamId), cancellationToken)
            .ConfigureAwait(false)).Data ?? throw new InvalidOperationException("The batch's exam could not be read.");

        var extractor = services.GetRequiredService<IScriptExtractor>();
        var input = new ScriptExtractionInput(pdf, pages.Select(page => new ScriptPageContent(page.PageNumber, page.TextLayer, page.Png)).ToList(),
            exam.Anchors);

        var result = await extractor.ExtractAsync(input, cancellationToken).ConfigureAwait(false);
        script.RecordAnswers(leaseId, result.Extractor, result.Answers, extraction.LowConfidenceThreshold, clock.GetUtcNow());
        LogExtracted(logger, batch.Id, script.PageCount, used + script.PageCount, result.Extractor);
    }

    private IReadOnlyList<ScriptPdfPage> Render(byte[] pdf)
    {
        var extraction = options.Value.Extraction;
        return reader.Read(pdf, extraction.RenderDpi, Math.Max(extraction.MaxPagesPerScript, scriptOptions.Value.MaxPages));
    }

    /// <summary>Reads the stored original and returns it only when its size and checksum still match the upload.</summary>
    private async Task<byte[]?> LoadOriginalAsync(IIntakeScriptStorage storage, Script script, CancellationToken cancellationToken)
    {
        var stream = await storage.OpenAsync(script.StorageKey, cancellationToken).ConfigureAwait(false);

        if (stream is null)
        {
            return null;
        }

        await using var lifetime = stream.ConfigureAwait(false);
        using var buffer = new MemoryStream();
        await stream.CopyToAsync(buffer, cancellationToken).ConfigureAwait(false);

        if (buffer.Length != script.SizeBytes || buffer.Length > scriptOptions.Value.MaxFileBytes)
        {
            return null;
        }

        var bytes = buffer.ToArray();
        return string.Equals(Convert.ToHexString(SHA256.HashData(bytes)), script.Sha256, StringComparison.OrdinalIgnoreCase) ? bytes : null;
    }

    private AsyncServiceScope CreateScope(Guid tenantId)
    {
        var scope = scopes.CreateAsyncScope();
        scope.ServiceProvider.GetRequiredService<IWorkspaceTenantOverride>().TenantId = tenantId;
        return scope;
    }

    private static string Describe(Exception exception)
    {
        return exception switch
        {
            RequestFailedException or HttpRequestException => "A storage or extraction service was unavailable. Retrying.",
            IOException => "A dependency was unavailable. Retrying.",
            _ => "Processing failed. Retrying."
        };
    }

    [LoggerMessage(Level = LogLevel.Warning, Message = "Intake script {ScriptId} attempt {Attempt} failed; it will be retried or queued.")]
    private static partial void LogRetry(ILogger logger, Guid scriptId, int attempt, Exception exception);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Intake script {ScriptId} is not a readable PDF.")]
    private static partial void LogUnreadable(ILogger logger, Guid scriptId, Exception exception);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Intake script {ScriptId} failed the safety scan ({ReasonCode}); it stays quarantined.")]
    private static partial void LogUnsafe(ILogger logger, Guid scriptId, string reasonCode);

    [LoggerMessage(Level = LogLevel.Information, Message = "Intake batch {BatchId}: extracted {Pages} pages with {Extractor}; batch total {BatchPages} pages.")]
    private static partial void LogExtracted(ILogger logger, Guid batchId, int pages, int batchPages, string extractor);

    [LoggerMessage(Level = LogLevel.Debug, Message = "Intake script {ScriptId} result superseded by another operation.")]
    private static partial void LogConflict(ILogger logger, Guid scriptId, Exception exception);
}
