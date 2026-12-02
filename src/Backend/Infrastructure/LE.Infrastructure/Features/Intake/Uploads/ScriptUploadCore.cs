using System.Buffers;
using System.Security.Cryptography;
using Azure;
using LE.Application.Features.Intake.Common;
using LE.Application.Features.Intake.Contracts;
using LE.Domain.Features.Intake.Batches.Entities;
using LE.Domain.Features.Intake.Common;
using LE.Domain.Features.Intake.Contracts;
using LE.Domain.Features.Intake.Scripts.Entities;
using LE.Domain.Features.Intake.Scripts.Enums;
using LE.Domain.Shared.Contracts.Common;
using LE.Infrastructure.Configuration;
using LE.Infrastructure.Features.Intake.Reading;
using LE.SharedKernel.Dtos.Common;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace LE.Infrastructure.Features.Intake.Uploads;

/// <summary>
/// The one upload path for staff and student scripts, following the KYC evidence pipeline: spool to a private
/// delete-on-close temp file with a size cap, check the PDF signature, hash it and refuse a duplicate, count pages,
/// save the private blob, then commit the record (deleting the blob if the commit fails). The script stays
/// unprocessed until it scans clean. Callers decide who may upload and build the script record.
/// </summary>
internal sealed partial class ScriptUploadCore(
    IIntakeUnitOfWork unit,
    IIntakeScriptStorage storage,
    ScriptPdfReader reader,
    ICurrentTenantProvider tenant,
    IOptions<IntakeScriptSettings> options,
    ILogger<ScriptUploadCore> logger)
{
    /// <param name="batch">The batch the script joins; the caller has checked access and that it takes uploads.</param>
    /// <param name="upload">The file as received.</param>
    /// <param name="create">Builds the script record from the checked file.</param>
    /// <param name="beforeCommit">Further changes saved in the same commit (a student upload replaces earlier ones).</param>
    /// <param name="cancellationToken">Cancels the upload.</param>
    public async Task<AppResponse<Script>> SaveAsync(
        IntakeBatch batch,
        ScriptUploadInput upload,
        Func<ScriptFile, Script> create,
        Func<Script, Task>? beforeCommit,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(batch);
        ArgumentNullException.ThrowIfNull(upload);
        ArgumentNullException.ThrowIfNull(create);
        var settings = options.Value;
        var safeName = upload.FileName.Replace('\\', '/').Split('/').Last().Trim();

        if (safeName.Length == 0 || safeName.Length > Script.FileNameMaxLength || safeName.Any(char.IsControl))
        {
            return AppResponses.Failure<Script>("The script file name is invalid.");
        }

        if (upload.Length <= 0 || upload.Length > settings.MaxFileBytes)
        {
            return AppResponses.Failure<Script>($"Choose a nonempty PDF of at most {settings.MaxFileBytes / 1_048_576} MB.");
        }

        var spool = CreateSpool();
        await using var spoolLifetime = spool.ConfigureAwait(false);
        var copied = await CopyBoundedAsync(upload.Content, spool, upload.Length, settings.MaxFileBytes, cancellationToken).ConfigureAwait(false);

        if (copied != upload.Length)
        {
            return AppResponses.Failure<Script>(copied < 0 ? "The file exceeds the upload size limit." : "The uploaded file is incomplete.");
        }

        if (spool.Length < 5)
        {
            return AppResponses.Failure<Script>("Upload a PDF file; the contents must be a PDF.");
        }

        spool.Position = 0;
        var signature = new byte[5];
        await spool.ReadExactlyAsync(signature, cancellationToken).ConfigureAwait(false);

        if (!signature.AsSpan().SequenceEqual("%PDF-"u8))
        {
            return AppResponses.Failure<Script>("Upload a PDF file; the contents must be a PDF.");
        }

        spool.Position = 0;
        var checksum = Convert.ToHexString(await SHA256.HashDataAsync(spool, cancellationToken).ConfigureAwait(false));
        var student = upload.DuplicateOfStudent;
        var duplicate = student is null
            ? await unit.Scripts.AnyAsync(item => item.BatchId == batch.Id && item.Sha256 == checksum, cancellationToken).ConfigureAwait(false)
            // A student may go back to a file they replaced earlier; only their current upload counts as a duplicate.
            : await unit.Scripts.AnyAsync(item => item.BatchId == batch.Id && item.Sha256 == checksum && item.SubmittedByStudentId == student
                && item.Status != ScriptStatus.Superseded && item.Status != ScriptStatus.Excluded, cancellationToken).ConfigureAwait(false);

        if (duplicate)
        {
            return AppResponses.Failure<Script>(student is null ? "This file is already in the batch." : "This file is already your current upload.");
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
            return AppResponses.Failure<Script>("The PDF could not be read. Upload an unencrypted PDF.");
        }

        if (pages < 1 || pages > settings.MaxPages)
        {
            return AppResponses.Failure<Script>($"A script must have between 1 and {settings.MaxPages} pages; this one has {pages}.");
        }

        Script script;
        var key = IntakeStorageKeys.Original(tenant.TenantId, batch.Id, Guid.CreateVersion7());

        try
        {
            script = create(new ScriptFile(safeName, key, checksum, upload.Length, pages));
        }
        catch (IntakeRuleException exception)
        {
            return AppResponses.Failure<Script>(exception.Message);
        }

        var saved = false;

        try
        {
            using var content = new MemoryStream(bytes, writable: false);
            await storage.SaveAsync(key, content, "application/pdf", cancellationToken).ConfigureAwait(false);
            saved = true;
            await unit.Scripts.CreateAsync(script, cancellationToken).ConfigureAwait(false);

            if (beforeCommit is not null)
            {
                await beforeCommit(script).ConfigureAwait(false);
            }

            await unit.CompleteAsync(cancellationToken).ConfigureAwait(false);
        }
        catch (DbUpdateException exception)
        {
            await CleanupAsync(key, saved).ConfigureAwait(false);
            LogFailure(logger, exception);
            return AppResponses.Failure<Script>("The batch changed during upload. Refresh and try again.");
        }
        catch (Exception exception) when (exception is RequestFailedException or IOException or HttpRequestException)
        {
            await CleanupAsync(key, saved).ConfigureAwait(false);
            LogFailure(logger, exception);
            return AppResponses.Failure<Script>(AppError.DependencyUnavailable("Script storage is unavailable. Try again shortly."));
        }

        return AppResponses.Success("Script uploaded.", script);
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
