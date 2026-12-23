using LE.Application.Features.Intake.Common;
using LE.Domain.Features.Intake.Contracts;
using LE.Domain.Features.Intake.Scripts.Enums;
using LE.SharedKernel.Dtos.Common;
using LE.SharedKernel.Features.AcademicRegistry.Common.Dtos;
using LE.SharedKernel.Features.Intake.Exceptions.Dtos;
using LE.SharedKernel.Features.Intake.Scripts.Dtos;
using MediatR;

namespace LE.Application.Features.Intake.Exceptions;

/// <summary>
/// The exception queue. Anyone with intake rights on the offering resolves: the Lead or Assistant lecturer, or an
/// exams clerk with intake.manage-all. A chosen student must be on the offering's active roster.
/// </summary>
internal sealed class ExceptionHandler(IIntakeUnitOfWork unit, ISender sender, TimeProvider clock)
    : IRequestHandler<ResolveExceptionCommand, AppResponse<ScriptDetailResponse>>,
        IRequestHandler<GetExceptionQueueQuery, AppResponse<AcademicPage<ExceptionQueueItemResponse>>>
{
    private const string NotFound = "Exception not found.";

    public Task<AppResponse<ScriptDetailResponse>> Handle(ResolveExceptionCommand request, CancellationToken cancellationToken)
    {
        return IntakeOutcome.RunAsync(async () =>
        {
            var scriptId = await unit.Scripts.FirstOrDefaultAsync(query => query
                .Where(script => script.Exceptions.Any(item => item.Id == request.ExceptionId))
                .Select(script => (Guid?)script.Id), cancellationToken).ConfigureAwait(false);

            var script = scriptId is { } id ? await unit.Scripts.LoadAsync(id, cancellationToken).ConfigureAwait(false) : null;

            if (script is null)
            {
                return AppResponses.NotFound<ScriptDetailResponse>(NotFound);
            }

            var (batch, _, problem) = await IntakeViews.LoadBatchAsync(unit, sender, request.Actor, script.BatchId, cancellationToken).ConfigureAwait(false);

            if (problem is not null)
            {
                return AppResponses.NotFound<ScriptDetailResponse>(NotFound);
            }

            var body = request.Request;
            var now = clock.GetUtcNow();
            string message;

            switch (body.Action.ToUpperInvariant())
            {
                case "ASSIGNSTUDENT":
                    var roster = await IntakeOfferingReader.RosterAsync(sender, batch!.CourseOfferingId, cancellationToken).ConfigureAwait(false);
                    var student = roster.FirstOrDefault(item => item.StudentId == body.StudentId);

                    if (student is null)
                    {
                        return AppResponses.Failure<ScriptDetailResponse>("Choose a student on the offering's active roster.");
                    }

                    var taken = await unit.Scripts.AnyAsync(item => item.BatchId == batch.Id && item.Id != script.Id && item.StudentId == student.StudentId
                        && item.Status != ScriptStatus.Excluded && item.Status != ScriptStatus.Superseded, cancellationToken).ConfigureAwait(false);

                    if (taken)
                    {
                        return AppResponses.Failure<ScriptDetailResponse>(
                            "That student already has a script in this batch. Exclude or reassign the other script first.");
                    }

                    script.AssignStudent(request.ExceptionId, student.StudentId, student.RegistrationNumber, request.Actor.UserId, body.Note, now);
                    message = "Student assigned.";
                    break;
                case "ACCEPT":
                    script.VerifyAnswer(request.ExceptionId, null, request.Actor.UserId, body.Note, now);
                    message = "Answer accepted.";
                    break;
                case "CORRECT":
                    script.VerifyAnswer(request.ExceptionId, body.Text ?? string.Empty, request.Actor.UserId, body.Note, now);
                    message = "Answer corrected.";
                    break;
                default:
                    script.Dismiss(request.ExceptionId, request.Actor.UserId, body.Note, now);
                    message = "Exception dismissed.";
                    break;
            }

            await IntakeBatchProgress.RefreshAsync(unit, script, now, cancellationToken).ConfigureAwait(false);
            await unit.CompleteAsync(cancellationToken).ConfigureAwait(false);
            await unit.PublishCommittedEventsAsync(cancellationToken).ConfigureAwait(false);
            var detail = await IntakeViews.ScriptDetailAsync(sender, script, batch!, request.Actor, cancellationToken).ConfigureAwait(false);
            return AppResponses.Success(message, detail);
        });
    }

    public async Task<AppResponse<AcademicPage<ExceptionQueueItemResponse>>> Handle(GetExceptionQueueQuery request, CancellationToken cancellationToken)
    {
        IntakeExceptionStatus? status = string.IsNullOrWhiteSpace(request.Status) ? IntakeExceptionStatus.Open
            : Enum.TryParse<IntakeExceptionStatus>(request.Status, true, out var parsed) ? parsed : null;

        var batches = await unit.Batches.ListAsync(query =>
        {
            var filtered = request.BatchId is { } batchId ? query.Where(item => item.Id == batchId) : query;
            return filtered.Select(item => new { item.Id, item.CourseOfferingId, item.ExamId });
        }, cancellationToken).ConfigureAwait(false);

        var offerings = await IntakeOfferingReader.ReadAsync(sender, batches.Select(item => item.CourseOfferingId).Distinct().ToList(),
            request.Actor.UserId, cancellationToken).ConfigureAwait(false);

        var visible = batches.Where(batch => IntakeAccessRules.Allows(request.Actor, offerings.GetValueOrDefault(batch.CourseOfferingId)))
            .ToDictionary(batch => batch.Id);

        if (request.BatchId is not null && visible.Count == 0)
        {
            return AppResponses.NotFound<AcademicPage<ExceptionQueueItemResponse>>(IntakeViews.NotFoundMessage);
        }

        var ids = visible.Keys.ToList();
        var total = (await unit.Scripts.ListAsync(query => query.Where(script => ids.Contains(script.BatchId))
            .SelectMany(script => script.Exceptions.Where(item => status == null || item.Status == status))
            .GroupBy(_ => 1).Select(group => group.Count()), cancellationToken).ConfigureAwait(false)).SingleOrDefault();

        var position = ListPaging.Resolve(request.Page, request.PageSize, total);
        var rows = await unit.Scripts.ListAsync(query => query.Where(script => ids.Contains(script.BatchId))
            .SelectMany(script => script.Exceptions.Where(item => status == null || item.Status == status),
                (script, item) => new { Exception = item, script.FileName, script.RegistrationNumber })
            .OrderBy(row => row.Exception.RaisedAt).ThenBy(row => row.Exception.Id)
            .Skip(position.Skip).Take(position.PageSize), cancellationToken).ConfigureAwait(false);

        var titles = await IntakeViews.ExamTitlesAsync(sender, rows.Select(row => visible[row.Exception.BatchId].ExamId).Distinct().ToList(), cancellationToken)
            .ConfigureAwait(false);

        var items = rows.Select(row =>
        {
            var batch = visible[row.Exception.BatchId];
            return new ExceptionQueueItemResponse(IntakeViews.ToResponse(row.Exception), row.FileName, row.RegistrationNumber,
                offerings.GetValueOrDefault(batch.CourseOfferingId)?.CourseCode ?? string.Empty, titles.GetValueOrDefault(batch.ExamId) ?? "Exam");
        }).ToList();

        return AppResponses.Success(new AcademicPage<ExceptionQueueItemResponse>(items, total, position.Page, position.PageSize));
    }
}
