using System.Globalization;
using System.Net;
using LE.Application.Features.AcademicRegistry.Students;
using LE.Application.Features.Intake.Common;
using LE.Application.Features.Shared.Notifications.Contracts.Interfaces;
using LE.Domain.Features.Intake.Contracts;
using LE.Domain.Features.Intake.Scripts.Events;
using LE.SharedKernel.Features.Shared.Notifications.Dtos;
using MediatR;
using Microsoft.Extensions.Logging;

namespace LE.Application.Features.Intake.Students;

/// <summary>
/// Emails the student a receipt once their upload passes the safety scan: exam, file, time, pages, short checksum
/// and the late flag. Delivery problems are logged and never undo the scan result.
/// </summary>
internal sealed partial class StudentReceiptEmailHandler(
    IIntakeUnitOfWork unit,
    ISender sender,
    IEmailService email,
    ILogger<StudentReceiptEmailHandler> logger) : INotificationHandler<StudentScriptAcceptedEvent>
{
    public async Task Handle(StudentScriptAcceptedEvent notification, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(notification);

        try
        {
            var student = (await sender.Send(new GetStudentEnrollmentsQuery(notification.StudentId), cancellationToken).ConfigureAwait(false)).Data;

            if (string.IsNullOrWhiteSpace(student?.Email))
            {
                LogNoEmail(logger, notification.ScriptId);
                return;
            }

            var batch = await unit.Batches.FindByIdAsync(notification.BatchId, cancellationToken).ConfigureAwait(false);
            var titles = batch is null ? new Dictionary<Guid, string>()
                : await IntakeViews.ExamTitlesAsync(sender, [batch.ExamId], cancellationToken).ConfigureAwait(false);

            var exam = batch is null ? "your exam" : titles.GetValueOrDefault(batch.ExamId) ?? "your exam";
            var checksum = notification.Sha256.Length > 12 ? notification.Sha256[..12] : notification.Sha256;
            var uploaded = notification.UploadedAt.UtcDateTime.ToString("dd MMM yyyy HH:mm", CultureInfo.InvariantCulture);
            var late = notification.IsLate ? "<p><strong>Late:</strong> this upload arrived after the deadline, within the grace period.</p>" : string.Empty;

            var body = $"<p>Hi {WebUtility.HtmlEncode(student.FullName)},</p>"
                + $"<p>We received your script for <strong>{WebUtility.HtmlEncode(exam)}</strong> and it passed the safety check.</p>"
                + "<ul>"
                + $"<li>File: {WebUtility.HtmlEncode(notification.FileName)}</li>"
                + $"<li>Uploaded: {uploaded} UTC</li>"
                + $"<li>Pages: {notification.PageCount}</li>"
                + $"<li>Checksum: {checksum}</li>"
                + "</ul>"
                + late
                + "<p>If you upload again before the deadline, the new file replaces this one.</p>";

            var result = await email.SendEmailAsync(new SendEmailRequest
            {
                To = student.Email,
                Subject = "Script received",
                Body = body
            }, cancellationToken).ConfigureAwait(false);

            if (!result.IsSuccess)
            {
                LogNotDelivered(logger, notification.ScriptId);
            }
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            LogFailed(logger, notification.ScriptId, exception);
        }
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "No receipt was sent for script {ScriptId}: the student has no roster email.")]
    private static partial void LogNoEmail(ILogger logger, Guid scriptId);

    [LoggerMessage(Level = LogLevel.Warning, Message = "The receipt email for script {ScriptId} was not delivered.")]
    private static partial void LogNotDelivered(ILogger logger, Guid scriptId);

    [LoggerMessage(Level = LogLevel.Error, Message = "Sending the receipt email for script {ScriptId} failed.")]
    private static partial void LogFailed(ILogger logger, Guid scriptId, Exception exception);
}
