using LE.Application.Features.AcademicRegistry.Students;
using LE.Domain.Features.Intake.Batches.Entities;
using LE.Domain.Features.Intake.Batches.Enums;
using LE.Domain.Features.Intake.Contracts;
using LE.Domain.Features.Intake.Scripts.Enums;
using LE.SharedKernel.Dtos.Common;
using LE.SharedKernel.Features.AcademicRegistry.Offerings.Dtos;
using LE.SharedKernel.Features.Submissions;
using LE.SharedKernel.Features.Submissions.Windows.Dtos;
using MediatR;

namespace LE.Application.Features.Intake.Students;

/// <summary>
/// Loads a student's windows and uploads and builds what the student sees. A window is the student's only when it is
/// a student submission window on an offering they are actively enrolled on; anything else is not found.
/// </summary>
public static class StudentWindowViews
{
    public const string NotFoundMessage = "Submission window not found.";

    public static async Task<StudentEnrollments?> EnrollmentsAsync(ISender sender, Guid studentId, CancellationToken cancellationToken)
    {
        return (await sender.Send(new GetStudentEnrollmentsQuery(studentId), cancellationToken).ConfigureAwait(false)).Data;
    }

    /// <summary>The window when it belongs to the student; null otherwise (callers answer not found).</summary>
    public static async Task<IntakeBatch?> LoadWindowAsync(
        IIntakeUnitOfWork unit,
        StudentEnrollments? enrollments,
        Guid batchId,
        CancellationToken cancellationToken)
    {
        if (enrollments is null)
        {
            return null;
        }

        var batch = await unit.Batches.LoadAsync(batchId, cancellationToken).ConfigureAwait(false);
        return batch is { IsStudentWindow: true } && enrollments.ActiveOfferingIds.Contains(batch.CourseOfferingId) ? batch : null;
    }

    public static Task<List<StudentUploadRow>> UploadsAsync(
        IIntakeUnitOfWork unit,
        IReadOnlyCollection<Guid> batchIds,
        Guid studentId,
        CancellationToken cancellationToken)
    {
        return unit.Scripts.ListAsync(query => query
            .Where(script => batchIds.Contains(script.BatchId) && script.SubmittedByStudentId == studentId)
            .OrderByDescending(script => script.UploadedAt).ThenByDescending(script => script.Id)
            .Select(script => new StudentUploadRow(script.Id, script.BatchId, script.FileName, script.Status, script.UploadedAt, script.PageCount,
                script.SizeBytes, script.Sha256, script.IsLate,
                script.Exceptions.Any(item => item.Kind == IntakeExceptionKind.MalwareDetected))), cancellationToken);
    }

    /// <summary>The upload that counts: the newest one still in play, else the newest one.</summary>
    public static StudentUploadRow? Current(IReadOnlyCollection<StudentUploadRow> uploads)
    {
        return uploads.FirstOrDefault(row => IntakeBatch.IsActiveStatus(row.Status)) ?? uploads.FirstOrDefault();
    }

    public static StudentWindowResponse ToWindow(
        IntakeBatch batch,
        OfferingAccessResponse? offering,
        string? examTitle,
        IReadOnlyCollection<StudentUploadRow> uploads,
        DateTimeOffset now)
    {
        var current = Current(uploads);
        var opensAt = batch.OpensAt ?? batch.CreatedAt;
        var dueAt = batch.DueAt ?? opensAt;
        var closesAt = batch.ClosesAt ?? dueAt;
        var canUpload = batch.AcceptsStudentUploadAt(now) && uploads.Count < SubmissionsAccess.MaxUploadsPerWindow;

        var windowStatus = batch.Status != IntakeBatchStatus.Open || now >= closesAt ? "Closed"
            : now < opensAt ? "Upcoming"
            : now > dueAt ? "Late"
            : "Open";

        return new StudentWindowResponse(batch.Id, batch.ExamId, examTitle ?? "Exam", offering?.CourseCode ?? string.Empty,
            offering?.CourseTitle ?? string.Empty, offering?.TermName ?? string.Empty, opensAt, dueAt, batch.GraceMinutes, closesAt, windowStatus,
            current is null ? "NotSubmitted" : SubmissionStatus(current), current?.IsLate ?? false, current?.UploadedAt, uploads.Count,
            SubmissionsAccess.MaxUploadsPerWindow, canUpload, batch.AcceptsStudentUploadAt(now));
    }

    public static StudentReceiptResponse ToReceipt(StudentUploadRow row)
    {
        ArgumentNullException.ThrowIfNull(row);
        var status = SubmissionStatus(row);
        var detail = status switch
        {
            "Received" => "Received. It is checked for safety before anything else.",
            "Checking" => "Passed the safety check. Your script is being read.",
            "Accepted" => "Accepted. It will be graded after the deadline.",
            "Problem" when row.FailedScan => "This file failed the safety check and will not be graded. Upload a clean copy.",
            "Problem" => "Your lecturer needs to check this upload. It stays in your submission meanwhile.",
            "Excluded" => "Your lecturer excluded this upload from grading.",
            "Replaced" => "Replaced by a later upload. It is kept for the record and not graded.",
            _ => null
        };

        return new StudentReceiptResponse(row.Id, row.BatchId, row.FileName, row.UploadedAt, row.PageCount, row.SizeBytes,
            row.Sha256.Length > 12 ? row.Sha256[..12] : row.Sha256, status, row.IsLate, detail);
    }

    public static AppResponse<T> NotFound<T>()
    {
        return AppResponses.NotFound<T>(NotFoundMessage);
    }

    private static string SubmissionStatus(StudentUploadRow row)
    {
        return row.Status switch
        {
            ScriptStatus.Uploaded => "Received",
            ScriptStatus.Scanned or ScriptStatus.Matched or ScriptStatus.Extracted => "Checking",
            ScriptStatus.Ready => "Accepted",
            ScriptStatus.Exception => "Problem",
            ScriptStatus.Excluded => "Excluded",
            ScriptStatus.Superseded => "Replaced",
            _ => "Received"
        };
    }
}
