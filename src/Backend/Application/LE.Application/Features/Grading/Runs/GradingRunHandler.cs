using LE.Application.Features.Grading.Common;
using LE.Application.Features.Grading.Contracts;
using LE.Application.Features.Intake.Grading;
using LE.Application.Utilities;
using LE.Domain.Features.Grading.Contracts;
using LE.Domain.Features.Grading.Runs.Enums;
using LE.SharedKernel.Dtos.Common;
using LE.SharedKernel.Features.AcademicRegistry.Common.Dtos;
using LE.SharedKernel.Features.Grading.Runs.Dtos;
using MediatR;

namespace LE.Application.Features.Grading.Runs;

/// <summary>
/// Run lists, details and lifecycle. Every request checks the actor's standing on the run's offering through the
/// named AcademicRegistry operation, and reads batches and exams through the named Intake and Assessment operations.
/// </summary>
internal sealed class GradingRunHandler(
    IGradingUnitOfWork unit,
    ISender sender,
    IGradeBlinding blinding,
    IGradingModel model,
    IGradingConfiguration configuration,
    TimeProvider clock)
    : IRequestHandler<GetMyGradingRunsQuery, AppResponse<AcademicPage<GradingRunSummaryResponse>>>,
        IRequestHandler<GetGradingRunQuery, AppResponse<GradingRunDetailResponse>>,
        IRequestHandler<GetGradableBatchesQuery, AppResponse<AcademicPage<GradableBatchResponse>>>,
        IRequestHandler<StartGradingRunCommand, AppResponse<GradingRunDetailResponse>>,
        IRequestHandler<CancelGradingRunCommand, AppResponse<GradingRunDetailResponse>>,
        IRequestHandler<ResumeGradingRunCommand, AppResponse<GradingRunDetailResponse>>
{
    public async Task<AppResponse<AcademicPage<GradingRunSummaryResponse>>> Handle(GetMyGradingRunsQuery request, CancellationToken cancellationToken)
    {
        GradingRunStatus? status = Enum.TryParse<GradingRunStatus>(request.Status, true, out var parsed) && Enum.IsDefined(parsed) ? parsed : null;
        var candidates = await unit.Runs.ListAsync(query =>
        {
            var filtered = status is { } wanted ? query.Where(item => item.Status == wanted) : query;
            return filtered.OrderByDescending(item => item.QueuedAt).ThenByDescending(item => item.Id)
                .Select(item => new { item.Id, item.CourseOfferingId, item.BatchId, item.ExamId });
        }, cancellationToken).ConfigureAwait(false);

        var offerings = await GradingViews.OfferingsAsync(sender, candidates.Select(item => item.CourseOfferingId).Distinct().ToList(), request.Actor.UserId,
            cancellationToken).ConfigureAwait(false);

        var hidden = await blinding.HiddenBatchesAsync(request.Actor.UserId,
            candidates.Select(run => new GradedBatchKey(run.BatchId, run.ExamId)).Distinct().ToList(), cancellationToken).ConfigureAwait(false);

        // Offering roles and blinding live outside Grading, so both apply before the page is cut. Only the page's runs load in full.
        var visible = candidates.Where(run => GradingAccessRules.Allows(request.Actor, offerings.GetValueOrDefault(run.CourseOfferingId))
            && !hidden.Contains(run.BatchId)).Select(run => run.Id).ToList();

        var position = ListPaging.Resolve(request.Page, request.PageSize, visible.Count);
        var ids = visible.Skip(position.Skip).Take(position.PageSize).ToList();
        var runs = await unit.Runs.ListAsync(query => query.Where(item => ids.Contains(item.Id))
            .OrderByDescending(item => item.QueuedAt).ThenByDescending(item => item.Id), cancellationToken).ConfigureAwait(false);

        var titles = await GradingViews.ExamTitlesAsync(sender, runs.Select(run => run.ExamId).Distinct().ToList(), cancellationToken).ConfigureAwait(false);

        var items = runs
            .Select(run => GradingViews.ToSummary(run, offerings.GetValueOrDefault(run.CourseOfferingId), titles.GetValueOrDefault(run.ExamId)))
            .ToList();

        return AppResponses.Success(new AcademicPage<GradingRunSummaryResponse>(items, visible.Count, position.Page, position.PageSize));
    }

    public async Task<AppResponse<GradingRunDetailResponse>> Handle(GetGradingRunQuery request, CancellationToken cancellationToken)
    {
        var (run, offering, problem) = await GradingViews.LoadRunAsync(unit, sender, blinding, request.Actor, request.RunId, cancellationToken).ConfigureAwait(false);

        if (problem is not null)
        {
            return AppResponses.Failure<GradingRunDetailResponse>(problem);
        }

        return AppResponses.Success(await GradingViews.RunDetailAsync(unit, sender, run!, offering, request.Actor, configuration.MaxRunCostUsd,
            cancellationToken).ConfigureAwait(false));
    }

    public async Task<AppResponse<AcademicPage<GradableBatchResponse>>> Handle(GetGradableBatchesQuery request, CancellationToken cancellationToken)
    {
        // Narrow to the actor's offerings first, so other lecturers' batches never crowd theirs out.
        var offerings = await GradingViews.AllowedOfferingsAsync(sender, request.Actor, cancellationToken).ConfigureAwait(false);
        var batches = offerings.Count == 0 ? []
            : (await sender.Send(new GetReadyBatchesForGradingQuery(offerings.Keys.ToList()), cancellationToken).ConfigureAwait(false)).Data ?? [];

        var hidden = await blinding.HiddenBatchesAsync(request.Actor.UserId, batches.Select(batch => new GradedBatchKey(batch.BatchId, batch.ExamId)).ToList(),
            cancellationToken).ConfigureAwait(false);

        var visible = batches.Where(batch => !hidden.Contains(batch.BatchId)).ToList();
        var titles = await GradingViews.ExamTitlesAsync(sender, visible.Select(batch => batch.ExamId).Distinct().ToList(), cancellationToken)
            .ConfigureAwait(false);

        var words = LabelSearch.Words(request.Search);
        var matching = visible.Where(batch =>
        {
            var offering = offerings[batch.CourseOfferingId];
            return LabelSearch.Matches(words, titles.GetValueOrDefault(batch.ExamId), offering.CourseCode, offering.CourseTitle, offering.TermName,
                $"Group {offering.GroupCode}");
        }).ToList();

        var batchIds = matching.Select(batch => batch.BatchId).ToList();
        var graded = (await unit.Runs.ListAsync(query => query.Where(run => batchIds.Contains(run.BatchId) && run.Status != GradingRunStatus.Cancelled)
            .Select(run => run.BatchId), cancellationToken).ConfigureAwait(false)).ToHashSet();

        var position = ListPaging.Resolve(request.Page, request.PageSize, matching.Count);

        // The sort is stable, so batches stay newest first within each half.
        var items = matching.OrderBy(batch => graded.Contains(batch.BatchId)).Skip(position.Skip).Take(position.PageSize).Select(batch =>
        {
            var offering = offerings[batch.CourseOfferingId];
            return new GradableBatchResponse(batch.BatchId, batch.ExamId, titles.GetValueOrDefault(batch.ExamId) ?? "Exam", offering.CourseCode,
                offering.CourseTitle, offering.TermName, offering.GroupCode, batch.SchemeVersion, batch.ReadyScripts, batch.ReadyAt,
                graded.Contains(batch.BatchId));
        }).ToList();

        return AppResponses.Success(new AcademicPage<GradableBatchResponse>(items, matching.Count, position.Page, position.PageSize));
    }

    public Task<AppResponse<GradingRunDetailResponse>> Handle(StartGradingRunCommand request, CancellationToken cancellationToken)
    {
        return GradingOutcome.RunAsync(async () =>
        {
            var batch = await GradingRunFactory.ReadBatchAsync(sender, request.Request.BatchId, cancellationToken).ConfigureAwait(false);

            if (batch is null)
            {
                return AppResponses.NotFound<GradingRunDetailResponse>("Batch not found.");
            }

            var offering = await GradingViews.OfferingAsync(sender, batch.CourseOfferingId, request.Actor.UserId, cancellationToken).ConfigureAwait(false);

            if (!GradingAccessRules.Allows(request.Actor, offering))
            {
                return AppResponses.NotFound<GradingRunDetailResponse>("Batch not found.");
            }

            if (await GradingViews.IsHiddenAsync(blinding, request.Actor, batch.BatchId, batch.ExamId, cancellationToken).ConfigureAwait(false))
            {
                return AppResponses.Failure<GradingRunDetailResponse>(AppError.Forbidden(GradingViews.Hidden));
            }

            if (await GradingRunFactory.HasOpenRunAsync(unit, batch.BatchId, cancellationToken).ConfigureAwait(false))
            {
                return AppResponses.Failure<GradingRunDetailResponse>("This batch is already being graded. Cancel that run first.");
            }

            var (run, problem) = await GradingRunFactory.CreateAsync(unit, batch, batch.SchemeVersion, GradingTrigger.Manual, model.Provider, model.Model,
                request.Actor.UserId, clock.GetUtcNow(), cancellationToken).ConfigureAwait(false);

            if (run is null)
            {
                return AppResponses.Failure<GradingRunDetailResponse>(problem!);
            }

            await unit.CompleteAsync(cancellationToken).ConfigureAwait(false);
            var detail = await GradingViews.RunDetailAsync(unit, sender, run, offering, request.Actor, configuration.MaxRunCostUsd, cancellationToken)
                .ConfigureAwait(false);

            return AppResponses.Success("Grading queued.", detail);
        });
    }

    public Task<AppResponse<GradingRunDetailResponse>> Handle(CancelGradingRunCommand request, CancellationToken cancellationToken)
    {
        return GradingOutcome.RunAsync(async () =>
        {
            var (run, offering, problem) = await GradingViews.LoadRunAsync(unit, sender, blinding, request.Actor, request.RunId, cancellationToken)
                .ConfigureAwait(false);

            if (problem is not null)
            {
                return AppResponses.Failure<GradingRunDetailResponse>(problem);
            }

            run!.Cancel(request.Actor.UserId, clock.GetUtcNow());
            await unit.CompleteAsync(cancellationToken).ConfigureAwait(false);
            var detail = await GradingViews.RunDetailAsync(unit, sender, run, offering, request.Actor, configuration.MaxRunCostUsd, cancellationToken)
                .ConfigureAwait(false);

            return AppResponses.Success("Run cancelled.", detail);
        });
    }

    public Task<AppResponse<GradingRunDetailResponse>> Handle(ResumeGradingRunCommand request, CancellationToken cancellationToken)
    {
        return GradingOutcome.RunAsync(async () =>
        {
            var (run, offering, problem) = await GradingViews.LoadRunAsync(unit, sender, blinding, request.Actor, request.RunId, cancellationToken)
                .ConfigureAwait(false);

            if (problem is not null)
            {
                return AppResponses.Failure<GradingRunDetailResponse>(problem);
            }

            run!.Resume();
            await unit.CompleteAsync(cancellationToken).ConfigureAwait(false);
            var detail = await GradingViews.RunDetailAsync(unit, sender, run, offering, request.Actor, configuration.MaxRunCostUsd, cancellationToken)
                .ConfigureAwait(false);

            return AppResponses.Success("Run resumed.", detail);
        });
    }
}
