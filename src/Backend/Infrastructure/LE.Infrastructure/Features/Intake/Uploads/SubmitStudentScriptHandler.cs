using LE.Application.Features.AcademicRegistry.Students;
using LE.Application.Features.Intake.Students;
using LE.Domain.Features.Intake.Common;
using LE.Domain.Features.Intake.Contracts;
using LE.Domain.Features.Intake.Scripts.Entities;
using LE.Domain.Features.Intake.Scripts.Enums;
using LE.SharedKernel.Dtos.Common;
using LE.SharedKernel.Features.Submissions;
using LE.SharedKernel.Features.Submissions.Windows.Dtos;
using MediatR;

namespace LE.Infrastructure.Features.Intake.Uploads;

/// <summary>
/// A student's own upload. The window must belong to the student (an active enrollment on its offering) and take
/// uploads now; the file then goes through the shared <see cref="ScriptUploadCore"/>. In the same commit the new
/// script supersedes the student's earlier uploads, whose files stay in storage for audit.
/// </summary>
internal sealed class SubmitStudentScriptHandler(
    IIntakeUnitOfWork unit,
    ISender sender,
    ScriptUploadCore core,
    TimeProvider clock) : IRequestHandler<SubmitStudentScriptCommand, AppResponse<StudentReceiptResponse>>
{
    private const string NotFound = "Submission window not found.";

    public async Task<AppResponse<StudentReceiptResponse>> Handle(SubmitStudentScriptCommand request, CancellationToken cancellationToken)
    {
        var studentId = request.Actor.StudentId;
        var enrollments = (await sender.Send(new GetStudentEnrollmentsQuery(studentId), cancellationToken).ConfigureAwait(false)).Data;
        var batch = await unit.Batches.LoadAsync(request.BatchId, cancellationToken).ConfigureAwait(false);

        if (batch is not { IsStudentWindow: true } || enrollments is null || !enrollments.ActiveOfferingIds.Contains(batch.CourseOfferingId))
        {
            return AppResponses.NotFound<StudentReceiptResponse>(NotFound);
        }

        var now = clock.GetUtcNow();
        bool isLate;

        try
        {
            isLate = batch.EnsureAcceptsStudentUpload(now);
        }
        catch (IntakeRuleException exception)
        {
            return AppResponses.Failure<StudentReceiptResponse>(exception.Message);
        }

        var used = await unit.Scripts.CountAsync(script => script.BatchId == batch.Id && script.SubmittedByStudentId == studentId, cancellationToken)
            .ConfigureAwait(false);

        if (used >= SubmissionsAccess.MaxUploadsPerWindow)
        {
            return AppResponses.Failure<StudentReceiptResponse>(
                $"You have used all {SubmissionsAccess.MaxUploadsPerWindow} uploads for this exam. Ask your lecturer if you need to change your script.");
        }

        var saved = await core.SaveAsync(batch, new ScriptUploadInput(request.FileName, request.Length, request.Content, studentId),
            file => Script.CreateStudentUpload(batch.Id, file.FileName, file.StorageKey, file.Sha256, file.SizeBytes, file.PageCount, studentId, isLate,
                request.Actor.UserId, now),
            script => SupersedeEarlierAsync(batch.Id, studentId, script.Id, request.Actor.UserId, now, cancellationToken), cancellationToken).ConfigureAwait(false);

        if (!saved.IsSuccess || saved.Data is not { } created)
        {
            return ScriptUploadFailure.As<StudentReceiptResponse>(saved);
        }

        return AppResponses.Success(isLate ? "Script uploaded after the deadline. It is marked late." : "Script uploaded.",
            StudentWindowViews.ToReceipt(new StudentUploadRow(created.Id, created.BatchId, created.FileName, created.Status, created.UploadedAt,
                created.PageCount, created.SizeBytes, created.Sha256, created.IsLate, false)));
    }

    private async Task SupersedeEarlierAsync(Guid batchId, Guid studentId, Guid keepId, string actorId, DateTimeOffset now, CancellationToken cancellationToken)
    {
        var earlier = await unit.Scripts.ListAsync(query => query
            .Where(script => script.BatchId == batchId && script.SubmittedByStudentId == studentId && script.Id != keepId
                && script.Status != ScriptStatus.Excluded && script.Status != ScriptStatus.Superseded)
            .Select(script => script.Id), cancellationToken).ConfigureAwait(false);

        foreach (var id in earlier)
        {
            var script = await unit.Scripts.LoadAsync(id, cancellationToken).ConfigureAwait(false);
            script?.Supersede(actorId, now);
        }
    }
}
