using LE.Application.Features.Assessment.Intake;
using LE.Application.Features.Intake.Common;
using LE.Application.Utilities;
using LE.Domain.Features.Intake.Batches.Entities;
using LE.Domain.Features.Intake.Batches.Enums;
using LE.Domain.Features.Intake.Common;
using LE.Domain.Features.Intake.Contracts;
using LE.SharedKernel.Dtos.Common;
using LE.SharedKernel.Features.AcademicRegistry.Common.Dtos;
using LE.SharedKernel.Features.Intake.Batches.Dtos;
using MediatR;
using LE.Application.Features.Intake.Students;

namespace LE.Application.Features.Intake.Batches;

/// <summary>
/// Batch manifest, submission and reads. Every request checks the actor's standing on the batch's offering through
/// the named AcademicRegistry operation, and reads the exam through the named Assessment operation.
/// </summary>
internal sealed class BatchHandler(IIntakeUnitOfWork unit, ISender sender, TimeProvider clock)
    : IRequestHandler<CreateBatchCommand, AppResponse<BatchDetailResponse>>,
        IRequestHandler<SubmitBatchCommand, AppResponse<BatchDetailResponse>>,
        IRequestHandler<ExtendWindowCommand, AppResponse<BatchDetailResponse>>,
        IRequestHandler<CloseWindowCommand, AppResponse<BatchDetailResponse>>,
        IRequestHandler<GetMyBatchesQuery, AppResponse<AcademicPage<BatchSummaryResponse>>>,
        IRequestHandler<GetBatchQuery, AppResponse<BatchDetailResponse>>,
        IRequestHandler<GetIntakeExamsQuery, AppResponse<AcademicPage<IntakeExamOptionResponse>>>
{
    public Task<AppResponse<BatchDetailResponse>> Handle(CreateBatchCommand request, CancellationToken cancellationToken)
    {
        return IntakeOutcome.RunAsync(async () =>
        {
            var body = request.Request;
            var exam = (await sender.Send(new GetPublishedExamForIntakeQuery(body.ExamId), cancellationToken).ConfigureAwait(false)).Data;

            if (exam is null)
            {
                return AppResponses.Failure<BatchDetailResponse>("Choose a published exam.");
            }

            var offering = await IntakeOfferingReader.ReadAsync(sender, exam.CourseOfferingId, request.Actor.UserId, cancellationToken)
                .ConfigureAwait(false);

            if (!IntakeAccessRules.Allows(request.Actor, offering))
            {
                return IntakeOutcome.Forbidden<BatchDetailResponse>("Only the offering's lead or assistant lecturers, or an exams clerk, can take its scripts.");
            }

            if (!string.Equals(exam.Status, "Published", StringComparison.Ordinal) || exam.SchemeVersion < 1)
            {
                return AppResponses.Failure<BatchDetailResponse>("Scripts can be taken in only for a published exam.");
            }

            var paper = IntakeOutcome.ParseEnum<PaperKind>(body.PaperKind, "Choose a supported paper kind.");
            var source = IntakeOutcome.ParseEnum<IntakeBatchSource>(body.Source, "Choose who uploads the scripts.");
            IntakeBatch batch;

            if (source == IntakeBatchSource.StudentSubmission)
            {
                if (!request.Actor.CanManageWindows)
                {
                    return IntakeOutcome.Forbidden<BatchDetailResponse>("Opening a student submission window needs the submission windows permission.");
                }

                var open = await unit.Batches.AnyAsync(item => item.ExamId == exam.ExamId && item.CourseOfferingId == exam.CourseOfferingId
                    && item.Source == IntakeBatchSource.StudentSubmission && item.Status == IntakeBatchStatus.Open, cancellationToken).ConfigureAwait(false);

                if (open)
                {
                    return AppResponses.Failure<BatchDetailResponse>("This exam already has an open student submission window. Extend or close it first.");
                }

                var roster = await IntakeOfferingReader.RosterAsync(sender, exam.CourseOfferingId, cancellationToken).ConfigureAwait(false);
                var now = clock.GetUtcNow();
                batch = IntakeBatch.CreateWindow(exam.ExamId, exam.CourseOfferingId, exam.TermId, exam.SchemeVersion, paper,
                    Math.Clamp(roster.Count, 1, IntakeBatch.MaxExpectedScripts), body.OpensAt ?? now,
                    body.DueAt ?? throw new IntakeRuleException("Enter the deadline."), body.GraceMinutes, request.Actor.UserId, now);
            }
            else
            {
                batch = IntakeBatch.Create(exam.ExamId, exam.CourseOfferingId, exam.TermId, exam.SchemeVersion, paper, body.Venue,
                    body.SittingDate ?? DateOnly.FromDateTime(clock.GetUtcNow().UtcDateTime), body.ExpectedScriptCount, request.Actor.UserId);
            }

            await unit.Batches.CreateAsync(batch, cancellationToken).ConfigureAwait(false);
            await unit.CompleteAsync(cancellationToken).ConfigureAwait(false);
            var detail = await IntakeViews.BatchDetailAsync(unit, sender, batch, offering, request.Actor, cancellationToken).ConfigureAwait(false);
            return AppResponses.Success(batch.IsStudentWindow ? "Submission window opened." : "Batch opened.", detail);
        });
    }

    public Task<AppResponse<BatchDetailResponse>> Handle(SubmitBatchCommand request, CancellationToken cancellationToken)
    {
        return IntakeOutcome.RunAsync(async () =>
        {
            var (batch, offering, problem) = await IntakeViews.LoadBatchAsync(unit, sender, request.Actor, request.BatchId, cancellationToken)
                .ConfigureAwait(false);

            if (problem is not null)
            {
                return AppResponses.Failure<BatchDetailResponse>(problem);
            }

            if (batch!.IsStudentWindow)
            {
                return AppResponses.Failure<BatchDetailResponse>("Close a student submission window with Close And Grade Now.");
            }

            var statuses = await unit.Scripts.ListAsync(query => query.Where(script => script.BatchId == batch.Id).Select(script => script.Status),
                cancellationToken).ConfigureAwait(false);

            batch.Submit(request.Actor.UserId, statuses, clock.GetUtcNow());
            await unit.CompleteAsync(cancellationToken).ConfigureAwait(false);
            await unit.PublishCommittedEventsAsync(cancellationToken).ConfigureAwait(false);
            var detail = await IntakeViews.BatchDetailAsync(unit, sender, batch, offering, request.Actor, cancellationToken).ConfigureAwait(false);
            return AppResponses.Success("Batch submitted. Uploads are closed.", detail);
        });
    }

    public Task<AppResponse<BatchDetailResponse>> Handle(ExtendWindowCommand request, CancellationToken cancellationToken)
    {
        return IntakeOutcome.RunAsync(async () =>
        {
            var (batch, offering, problem) = await IntakeViews.LoadBatchAsync(unit, sender, request.Actor, request.BatchId, cancellationToken)
                .ConfigureAwait(false);

            if (problem is not null)
            {
                return AppResponses.Failure<BatchDetailResponse>(problem);
            }

            batch!.ExtendWindow(request.Request.DueAt, request.Request.GraceMinutes, clock.GetUtcNow());
            await unit.CompleteAsync(cancellationToken).ConfigureAwait(false);
            var detail = await IntakeViews.BatchDetailAsync(unit, sender, batch, offering, request.Actor, cancellationToken).ConfigureAwait(false);
            return AppResponses.Success("Deadline updated.", detail);
        });
    }

    public Task<AppResponse<BatchDetailResponse>> Handle(CloseWindowCommand request, CancellationToken cancellationToken)
    {
        return IntakeOutcome.RunAsync(async () =>
        {
            var (batch, offering, problem) = await IntakeViews.LoadBatchAsync(unit, sender, request.Actor, request.BatchId, cancellationToken)
                .ConfigureAwait(false);

            if (problem is not null)
            {
                return AppResponses.Failure<BatchDetailResponse>(problem);
            }

            if (await LatestUploadPerStudent.EnforceAsync(unit, batch!.Id, request.Actor.UserId, clock.GetUtcNow(), cancellationToken)
                .ConfigureAwait(false) > 0)
            {
                await unit.CompleteAsync(cancellationToken).ConfigureAwait(false);
            }

            var statuses = await unit.Scripts.ListAsync(query => query.Where(script => script.BatchId == batch.Id).Select(script => script.Status),
                cancellationToken).ConfigureAwait(false);

            batch.CloseWindow(request.Actor.UserId, statuses, clock.GetUtcNow());
            await unit.CompleteAsync(cancellationToken).ConfigureAwait(false);
            await unit.PublishCommittedEventsAsync(cancellationToken).ConfigureAwait(false);
            var detail = await IntakeViews.BatchDetailAsync(unit, sender, batch, offering, request.Actor, cancellationToken).ConfigureAwait(false);
            return AppResponses.Success(batch.Status == IntakeBatchStatus.Closed
                ? "Window closed. Nobody submitted, so there is nothing to grade."
                : "Window closed. Grading starts when every submission is ready.", detail);
        });
    }

    public async Task<AppResponse<AcademicPage<BatchSummaryResponse>>> Handle(GetMyBatchesQuery request, CancellationToken cancellationToken)
    {
        IntakeBatchStatus? status = Enum.TryParse<IntakeBatchStatus>(request.Status, true, out var parsed) ? parsed : null;
        var candidates = await unit.Batches.ListAsync(query =>
        {
            var filtered = status is { } wanted ? query.Where(item => item.Status == wanted) : query;
            return filtered.OrderByDescending(item => item.CreatedAt).ThenByDescending(item => item.Id)
                .Select(item => new { item.Id, item.CourseOfferingId });
        }, cancellationToken).ConfigureAwait(false);

        var offerings = await IntakeOfferingReader.ReadAsync(sender, candidates.Select(item => item.CourseOfferingId).Distinct().ToList(),
            request.Actor.UserId, cancellationToken).ConfigureAwait(false);

        // Offering roles live in AcademicRegistry, so access is checked before the page is cut. Only the page's batches load in full.
        var visible = candidates.Where(batch => IntakeAccessRules.Allows(request.Actor, offerings.GetValueOrDefault(batch.CourseOfferingId)))
            .Select(batch => batch.Id).ToList();

        var position = ListPaging.Resolve(request.Page, request.PageSize, visible.Count);
        var ids = visible.Skip(position.Skip).Take(position.PageSize).ToList();
        var batches = await unit.Batches.ListAsync(query => query.Where(item => ids.Contains(item.Id))
            .OrderByDescending(item => item.CreatedAt).ThenByDescending(item => item.Id), cancellationToken).ConfigureAwait(false);

        var scripts = (await IntakeViews.ScriptRowsAsync(unit, ids, cancellationToken).ConfigureAwait(false))
            .ToLookup(script => script.BatchId);

        var titles = await IntakeViews.ExamTitlesAsync(sender, batches.Select(batch => batch.ExamId).Distinct().ToList(), cancellationToken)
            .ConfigureAwait(false);

        var items = batches
            .Select(batch => IntakeViews.ToSummary(batch, offerings.GetValueOrDefault(batch.CourseOfferingId), titles.GetValueOrDefault(batch.ExamId),
                scripts[batch.Id].ToList()))
            .ToList();

        return AppResponses.Success(new AcademicPage<BatchSummaryResponse>(items, visible.Count, position.Page, position.PageSize));
    }

    public async Task<AppResponse<BatchDetailResponse>> Handle(GetBatchQuery request, CancellationToken cancellationToken)
    {
        var (batch, offering, problem) = await IntakeViews.LoadBatchAsync(unit, sender, request.Actor, request.BatchId, cancellationToken)
            .ConfigureAwait(false);

        if (problem is not null)
        {
            return AppResponses.Failure<BatchDetailResponse>(problem);
        }

        return AppResponses.Success(await IntakeViews.BatchDetailAsync(unit, sender, batch!, offering, request.Actor, cancellationToken).ConfigureAwait(false));
    }

    public async Task<AppResponse<AcademicPage<IntakeExamOptionResponse>>> Handle(GetIntakeExamsQuery request, CancellationToken cancellationToken)
    {
        // Narrow to the actor's offerings first, so other lecturers' exams never crowd theirs out.
        var offerings = await IntakeOfferingReader.AllowedAsync(sender, request.Actor, cancellationToken).ConfigureAwait(false);
        var exams = offerings.Count == 0 ? []
            : (await sender.Send(new GetPublishedExamsForIntakeQuery(offerings.Keys.ToList()), cancellationToken).ConfigureAwait(false)).Data ?? [];

        var words = LabelSearch.Words(request.Search);
        var matching = exams.Where(exam =>
        {
            var offering = offerings[exam.CourseOfferingId];
            return LabelSearch.Matches(words, exam.Title, offering.CourseCode, offering.CourseTitle, offering.TermName, $"Group {offering.GroupCode}");
        }).ToList();

        var position = ListPaging.Resolve(request.Page, request.PageSize, matching.Count);
        var items = matching.Skip(position.Skip).Take(position.PageSize)
            .Select(exam =>
            {
                var offering = offerings[exam.CourseOfferingId];
                return new IntakeExamOptionResponse(exam.ExamId, exam.Title, exam.Kind, exam.CourseOfferingId, offering.CourseCode, offering.CourseTitle,
                    offering.TermName, offering.GroupCode, exam.ScheduledOn, exam.SchemeVersion);
            })
            .ToList();

        return AppResponses.Success(new AcademicPage<IntakeExamOptionResponse>(items, matching.Count, position.Page, position.PageSize));
    }
}
