using System.Buffers;
using System.Security.Cryptography;
using Azure;
using LE.Application.Features.AcademicRegistry.Offerings;
using LE.Application.Features.Intake.Common;
using LE.Application.Features.Intake.Contracts;
using LE.Application.Features.Intake.Scripts;
using LE.Domain.Features.Intake.Common;
using LE.Domain.Features.Intake.Contracts;
using LE.Domain.Features.Intake.Scripts.Entities;
using LE.Domain.Shared.Contracts.Common;
using LE.Infrastructure.Configuration;
using LE.Infrastructure.Features.Intake.Reading;
using LE.SharedKernel.Dtos.Common;
using LE.SharedKernel.Features.Intake.Scripts.Dtos;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace LE.Infrastructure.Features.Intake.Uploads;

/// <summary>
/// Script upload, following the KYC evidence pipeline: spool to a private delete-on-close temp file with a size cap,
/// check the PDF signature, hash it and refuse a file already in the batch, count pages, save the private blob, then
/// commit the record (deleting the blob if the commit fails). The script stays unprocessed until it scans clean.
/// </summary>
internal sealed partial class UploadScriptHandler(
    IIntakeUnitOfWork unit,
    ISender sender,
    IIntakeScriptStorage storage,
    ScriptPdfReader reader,
    ICurrentTenantProvider tenant,
    IOptions<IntakeScriptSettings> options,
    TimeProvider clock,
    ILogger<UploadScriptHandler> logger) : IRequestHandler<UploadScriptCommand, AppResponse<ScriptSummaryResponse>>
{
    public async Task<AppResponse<ScriptSummaryResponse>> Handle(UploadScriptCommand request, CancellationToken cancellationToken)
    {
        var settings = options.Value;
        var batch = await unit.Batches.LoadAsync(request.BatchId, cancellationToken).ConfigureAwait(false);
        var offerings = batch is null ? null : (await sender.Send(new GetOfferingAccessQuery([batch.CourseOfferingId], request.Actor.UserId),
            cancellationToken).ConfigureAwait(false)).Data;

        var access = offerings is { Count: > 0 } ? offerings[0] : null;

        if (batch is null || !IntakeAccessRules.Allows(request.Actor, access))
        {
            return AppResponses.NotFound<ScriptSummaryResponse>("Batch not found.");
        }

        if (!batch.AcceptsUploads)
        {
            return AppResponses.Failure<ScriptSummaryResponse>("Uploads are closed for this batch.");
        }

        var safeName = request.FileName.Replace('\\', '/').Split('/').Last().Trim();

        if (safeName.Length == 0 || safeName.Length > Script.FileNameMaxLength || safeName.Any(char.IsControl))
        {
            return AppResponses.Failure<ScriptSummaryResponse>("The script file name is invalid.");
        }

        if (request.Length <= 0 || request.Length > settings.MaxFileBytes)
        {
            return AppResponses.Failure<ScriptSummaryResponse>($"Choose a nonempty PDF of at most {settings.MaxFileBytes / 1_048_576} MB.");
        }

        var spool = CreateSpool();
        await using var spoolLifetime = spool.ConfigureAwait(false);
        var copied = await CopyBoundedAsync(request.Content, spool, request.Length, settings.MaxFileBytes, cancellationToken).ConfigureAwait(false);

        if (copied != request.Length)
        {
            return AppResponses.Failure<ScriptSummaryResponse>(copied < 0 ? "The file exceeds the upload size limit." : "The uploaded file is incomplete.");
        }

        if (spool.Length < 5)
        {
            return AppResponses.Failure<ScriptSummaryResponse>("Upload a PDF file; the contents must be a PDF.");
        }

        spool.Position = 0;
        var signature = new byte[5];
        await spool.ReadExactlyAsync(signature, cancellationToken).ConfigureAwait(false);

        if (!signature.AsSpan().SequenceEqual("%PDF-"u8))
        {
            return AppResponses.Failure<ScriptSummaryResponse>("Upload a PDF file; the contents must be a PDF.");
        }

        spool.Position = 0;
        var checksum = Convert.ToHexString(await SHA256.HashDataAsync(spool, cancellationToken).ConfigureAwait(false));

        if (await unit.Scripts.AnyAsync(item => item.BatchId == batch.Id && item.Sha256 == checksum, cancellationToken).ConfigureAwait(false))
        {
            return AppResponses.Failure<ScriptSummaryResponse>("This file is already in the batch.");
        }

        spool.Position = 0;
        var bytes = new byte[spool.Length];
        await spool.ReadExactlyAsync(bytes, cancellationToken).ConfigureAwait(false);
        int pages;

        try
        {
            pages = reader.CountPages(bytes);
        }
        catch (InvalidDataException exception)
        {
            LogUnreadable(logger, exception);
            return AppResponses.Failure<ScriptSummaryResponse>("The PDF could not be read. Upload an unencrypted PDF.");
        }

        if (pages < 1 || pages > settings.MaxPages)
        {
            return AppResponses.Failure<ScriptSummaryResponse>($"A script must have between 1 and {settings.MaxPages} pages; this one has {pages}.");
        }

        Script script;
        var key = IntakeStorageKeys.Original(tenant.TenantId, batch.Id, Guid.CreateVersion7());

        try
        {
            script = Script.Create(batch.Id, safeName, key, checksum, request.Length, pages, request.RegistrationNumber, request.Actor.UserId,
                clock.GetUtcNow());
        }
        catch (IntakeRuleException exception)
        {
            return AppResponses.Failure<ScriptSummaryResponse>(exception.Message);
        }

        var saved = false;

        try
        {
            using var content = new MemoryStream(bytes, writable: false);
            await storage.SaveAsync(key, content, "application/pdf", cancellationToken).ConfigureAwait(false);
            saved = true;
            await unit.Scripts.CreateAsync(script, cancellationToken).ConfigureAwait(false);
            await unit.CompleteAsync(cancellationToken).ConfigureAwait(false);
        }
        catch (DbUpdateException exception)
        {
            await CleanupAsync(key, saved).ConfigureAwait(false);
            LogFailure(logger, exception);
            return AppResponses.Failure<ScriptSummaryResponse>("The batch changed during upload. Refresh and try again.");
        }
        catch (Exception exception) when (exception is RequestFailedException or IOException or HttpRequestException)
        {
            await CleanupAsync(key, saved).ConfigureAwait(false);
            LogFailure(logger, exception);
            return AppResponses.Failure<ScriptSummaryResponse>(AppError.DependencyUnavailable("Script storage is unavailable. Try again shortly."));
        }

        return AppResponses.Success("Script uploaded.", new ScriptSummaryResponse(script.Id, script.BatchId, script.FileName, script.Status.ToString(), null,
            null, null, null, null, script.PageCount, 0, script.UploadedAt));
    }

    private static FileStream CreateSpool()
    {
        var options = new FileStreamOptions
        {
            Mode = FileMode.CreateNew,
            Access = FileAccess.ReadWrite,
            Share = FileShare.None,
            BufferSize = 81920,
            Options = FileOptions.Asynchronous | FileOptions.DeleteOnClose
        };

        if (!OperatingSystem.IsWindows())
        {
            options.UnixCreateMode = UnixFileMode.UserRead | UnixFileMode.UserWrite;
        }

        return new FileStream(Path.Combine(Path.GetTempPath(), $"le-intake-{Guid.CreateVersion7():N}"), options);
    }

    /// <summary>Copies at most the declared length and the configured cap. Returns -1 when either is exceeded.</summary>
    private static async Task<long> CopyBoundedAsync(Stream source, Stream target, long declared, long cap, CancellationToken cancellationToken)
    {
        var buffer = ArrayPool<byte>.Shared.Rent(81920);

        try
        {
            long total = 0;
            int read;

            while ((read = await source.ReadAsync(buffer, cancellationToken).ConfigureAwait(false)) > 0)
            {
                total += read;

                if (total > cap || total > declared)
                {
                    return -1;
                }

                await target.WriteAsync(buffer.AsMemory(0, read), cancellationToken).ConfigureAwait(false);
            }

            return total;
        }
        finally
        {
            ArrayPool<byte>.Shared.Return(buffer, clearArray: true);
        }
    }

    private async Task CleanupAsync(string key, bool saved)
    {
        if (!saved)
        {
            return;
        }

        try
        {
            await storage.DeleteAsync(key, CancellationToken.None).ConfigureAwait(false);
        }
        catch (Exception exception) when (exception is RequestFailedException or IOException or HttpRequestException)
        {
            LogFailure(logger, exception);
        }
    }

    [LoggerMessage(Level = LogLevel.Warning, Message = "Intake script upload failed.")]
    private static partial void LogFailure(ILogger logger, Exception exception);

    [LoggerMessage(Level = LogLevel.Information, Message = "Rejected an intake upload that is not a readable PDF.")]
    private static partial void LogUnreadable(ILogger logger, Exception exception);
}
