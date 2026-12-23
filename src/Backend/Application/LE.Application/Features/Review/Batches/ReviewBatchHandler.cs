using LE.Application.Features.Grading.Review;
using LE.Application.Features.Review.Common;
using LE.Application.Features.Review.SecondMarkings;
using LE.Domain.Features.Review.Batches.Entities;
using LE.Domain.Features.Review.Batches.Enums;
using LE.Domain.Features.Review.Contracts;
using LE.Domain.Features.Review.Scripts.Entities;
using LE.Domain.Features.Review.Scripts.Enums;
using LE.Domain.Features.Review.SecondMarkings.Enums;
using LE.SharedKernel.Dtos.Common;
using LE.SharedKernel.Features.AcademicRegistry.Offerings.Dtos;
using LE.SharedKernel.Features.Review.Batches.Dtos;
using MediatR;

namespace LE.Application.Features.Review.Batches;

/// <summary>Batch lists, details, history and bulk approval, each behind the offering's row-level rule.</summary>
internal sealed class ReviewBatchHandler(IReviewUnitOfWork unit, ISender sender, TimeProvider clock)
    : IRequestHandler<GetReviewBatchesQuery, AppResponse<IReadOnlyList<ReviewBatchSummaryResponse>>>,
        IRequestHandler<GetReviewBatchQuery, AppResponse<ReviewBatchDetailResponse>>,
        IRequestHandler<GetReviewHistoryQuery, AppResponse<ReviewHistoryResponse>>,
        IRequestHandler<ApproveUnflaggedCommand, AppResponse<BulkApproveResponse>>
{
    private const int MaxPageSize = 100;

    public async Task<AppResponse<IReadOnlyList<ReviewBatchSummaryResponse>>> Handle(GetReviewBatchesQuery request, CancellationToken cancellationToken)
    {
        await CreateMissingAsync(request.Actor, cancellationToken).ConfigureAwait(false);

        var reviews = await unit.Batches.ListAsync(query => query.OrderByDescending(review => review.CreatedAt).ThenByDescending(review => review.Id),
            cancellationToken).ConfigureAwait(false);

        var offerings = await ReviewViews.OfferingsAsync(sender, reviews.Select(review => review.CourseOfferingId).Distinct().ToList(),
            request.Actor.UserId, cancellationToken).ConfigureAwait(false);

        var visible = reviews.Where(review => ReviewAccessRules.Allows(request.Actor, offerings.GetValueOrDefault(review.CourseOfferingId),
            ReviewCapability.View)).ToList();

        var ids = visible.Select(review => review.Id).ToList();
        var titles = await ReviewViews.ExamTitlesAsync(sender, visible.Select(review => review.ExamId).Distinct().ToList(), cancellationToken)
            .ConfigureAwait(false);

        var sittings = await ReviewViews.SittingsAsync(sender, visible.Select(review => review.BatchId).ToList(), cancellationToken).ConfigureAwait(false);

        var counts = (await unit.Scripts.ListAsync(query => query.Where(script => ids.Contains(script.BatchReviewId) && !script.IsExcluded)
            .GroupBy(script => script.BatchReviewId)
            .Select(group => new
            {
                Id = group.Key,
                Total = group.Count(),
                Approved = group.Count(script => script.Status == ScriptReviewStatus.Approved),
                Flagged = group.Count(script => script.UnsettledFlagCount > 0)
            }), cancellationToken).ConfigureAwait(false)).ToDictionary(item => item.Id);

        var contributors = (await unit.Batches.ListAsync(query => query.Where(review => ids.Contains(review.Id)).SelectMany(review => review.Contributors),
            cancellationToken).ConfigureAwait(false)).ToLookup(item => item.BatchReviewId, item => item.UserId);

        var waiting = await WaitingInSecondMarkingAsync(visible, offerings, request.Actor, cancellationToken).ConfigureAwait(false);

        IReadOnlyList<ReviewBatchSummaryResponse> result = visible.Select(review =>
        {
            var count = counts.GetValueOrDefault(review.Id);
            var contributed = contributors[review.Id].Contains(request.Actor.UserId, StringComparer.OrdinalIgnoreCase);
            return ReviewViews.Summary(review, offerings.GetValueOrDefault(review.CourseOfferingId), titles.GetValueOrDefault(review.ExamId),
                sittings.GetValueOrDefault(review.BatchId), request.Actor, contributed, waiting.Contains(review.Id),
                count?.Total ?? 0, count?.Approved ?? 0, count?.Flagged ?? 0);
        }).ToList();

        return AppResponses.Success(result);
    }

    public Task<AppResponse<ReviewBatchDetailResponse>> Handle(GetReviewBatchQuery request, CancellationToken cancellationToken)
    {
        return ReviewOutcome.RunAsync(async () =>
        {
            var target = await FindAsync(request.Id, cancellationToken).ConfigureAwait(false);

            if (target is not { } batch)
            {
                return AppResponses.NotFound<ReviewBatchDetailResponse>(ReviewViews.BatchNotFound);
            }

            var offering = await ReviewViews.OfferingAsync(sender, batch.OfferingId, request.Actor, cancellationToken).ConfigureAwait(false);

            if (!ReviewAccessRules.Allows(request.Actor, offering, ReviewCapability.View))
            {
                return AppResponses.NotFound<ReviewBatchDetailResponse>(ReviewViews.BatchNotFound);
            }

            var review = await ReviewSync.EnsureAsync(unit, sender, batch.BatchId, cancellationToken).ConfigureAwait(false);

            return review is null
                ? AppResponses.NotFound<ReviewBatchDetailResponse>(ReviewViews.BatchNotFound)
                : AppResponses.Success(await ReviewViews.BatchDetailAsync(unit, sender, review, offering, request.Actor, cancellationToken).ConfigureAwait(false));
        });
    }

    public async Task<AppResponse<ReviewHistoryResponse>> Handle(GetReviewHistoryQuery request, CancellationToken cancellationToken)
    {
        var (review, _, problem) = await ReviewViews.LoadBatchAsync(unit, sender, request.Actor, request.BatchReviewId, ReviewCapability.View,
            cancellationToken).ConfigureAwait(false);

        if (problem is not null)
        {
            return AppResponses.Failure<ReviewHistoryResponse>(problem);
        }

        var page = Math.Max(1, request.Page);
        var pageSize = Math.Clamp(request.PageSize, 1, MaxPageSize);
        var total = await unit.Batches.FirstOrDefaultAsync(query => query.Where(item => item.Id == review!.Id).Select(item => item.Actions.Count),
            cancellationToken).ConfigureAwait(false);

        var actions = await unit.Batches.ListAsync(query => query.Where(item => item.Id == review!.Id).SelectMany(item => item.Actions)
            .OrderByDescending(action => action.OccurredAt).ThenByDescending(action => action.Id)
            .Skip((page - 1) * pageSize).Take(pageSize), cancellationToken).ConfigureAwait(false);

        // Comments can say what a mark was, so the second marker reads only their own until moderation.
        var hidden = review!.HidesMarksFrom(request.Actor.UserId);
        var items = actions.Select(action => new ReviewActionResponse(action.Kind.ToString(), action.UserId, action.Subject,
            hidden && !string.Equals(action.UserId, request.Actor.UserId, StringComparison.OrdinalIgnoreCase) ? null : action.Comment, action.OccurredAt)).ToList();

        return AppResponses.Success(new ReviewHistoryResponse(items, page, pageSize, total));
    }

    public Task<AppResponse<BulkApproveResponse>> Handle(ApproveUnflaggedCommand request, CancellationToken cancellationToken)
    {
        return ReviewOutcome.RunAsync(async () =>
        {
            var (review, offering, problem) = await ReviewViews.LoadBatchAsync(unit, sender, request.Actor, request.BatchReviewId, ReviewCapability.Mark,
                cancellationToken).ConfigureAwait(false);

            if (problem is not null)
            {
                return AppResponses.Failure<BulkApproveResponse>(problem);
            }

            var now = clock.GetUtcNow();
            var scripts = await unit.Scripts.LoadForBatchAsync(review!.Id, cancellationToken).ConfigureAwait(false);
            var grades = (await sender.Send(new GetGradesForReviewQuery(review.BatchId), cancellationToken).ConfigureAwait(false)).Data;
            var skipped = new List<BulkSkipResponse>();
            var approved = 0;

            foreach (var script in ReviewViews.InOrder(scripts.Where(item => !item.IsExcluded && !item.IsApproved)))
            {
                if (SkipReason(script, grades) is { } reason)
                {
                    skipped.Add(new BulkSkipResponse(script.Id, script.RegistrationNumber, reason));
                    continue;
                }

                script.Approve(request.Actor.UserId, now);
                approved++;
            }

            if (approved > 0)
            {
                review.RecordMarking(request.Actor.UserId, ReviewActionKind.UnflaggedApproved, approved == 1 ? "1 script" : $"{approved} scripts", null, now);
                await unit.SaveAsync(cancellationToken).ConfigureAwait(false);
                await unit.PublishCommittedEventsAsync(cancellationToken).ConfigureAwait(false);
            }

            var detail = await ReviewViews.BatchDetailAsync(unit, sender, review, offering, request.Actor, cancellationToken).ConfigureAwait(false);
            return AppResponses.Success(new BulkApproveResponse(approved, skipped, detail));
        });
    }

    /// <summary>The batches whose second marking waits for the actor.</summary>
    private async Task<IReadOnlySet<Guid>> WaitingInSecondMarkingAsync(
        IReadOnlyList<BatchReview> visible,
        IReadOnlyDictionary<Guid, OfferingAccessResponse> offerings,
        ReviewActor actor,
        CancellationToken cancellationToken)
    {
        var ids = visible.Where(review => review.Status == BatchReviewStatus.InSecondMarking).Select(review => review.Id).ToList();
        var waiting = new HashSet<Guid>();

        if (ids.Count == 0)
        {
            return waiting;
        }

        var markings = (await unit.SecondMarkings.ListAsync(query => query.Where(marking => ids.Contains(marking.BatchReviewId) && !marking.IsSuperseded
            && marking.Status != SecondMarkingStatus.Settled), cancellationToken).ConfigureAwait(false)).ToLookup(marking => marking.BatchReviewId);

        foreach (var id in ids)
        {
            // Loaded with its contributors, which decide who speaks for which side.
            if (await unit.Batches.LoadAsync(id, cancellationToken).ConfigureAwait(false) is { } review
                && markings[id].Any(marking => SecondMarkingViews.WaitsFor(review, offerings.GetValueOrDefault(review.CourseOfferingId), actor, marking)))
            {
                waiting.Add(id);
            }
        }

        return waiting;
    }

    private static string? SkipReason(ScriptReview script, GradesForReview? grades)
    {
        var grade = grades?.Grades.FirstOrDefault(item => item.ScriptId == script.ScriptId);

        return script switch
        {
            { IsLocked: true } => "Locked",
            { IsTouched: true } => "Already edited",
            { FlagCount: > 0 } => "Flagged",
            { MissingCount: > 0 } => "Missing marks",
            _ when grades?.PendingScriptIds.Contains(script.ScriptId) == true => "Being graded again",
            _ when grade is null || grade.GradeId != script.SourceGradeId => "New AI grade available",
            _ when !grade.IsClean => "Flagged",
            _ => script.IsClean ? null : "Needs checking"
        };
    }

    /// <summary>The intake batch and offering behind a review id or an intake batch id.</summary>
    private async Task<(Guid BatchId, Guid OfferingId)?> FindAsync(Guid id, CancellationToken cancellationToken)
    {
        var review = await unit.Batches.FirstOrDefaultAsync(item => item.Id == id || item.BatchId == id, cancellationToken).ConfigureAwait(false);

        if (review is not null)
        {
            return (review.BatchId, review.CourseOfferingId);
        }

        var graded = (await sender.Send(new GetGradedBatchesForReviewQuery(), cancellationToken).ConfigureAwait(false)).Data ?? [];
        var batch = graded.FirstOrDefault(item => item.BatchId == id);
        return batch is null ? null : (batch.BatchId, batch.CourseOfferingId);
    }

    private async Task CreateMissingAsync(ReviewActor actor, CancellationToken cancellationToken)
    {
        var graded = (await sender.Send(new GetGradedBatchesForReviewQuery(), cancellationToken).ConfigureAwait(false)).Data ?? [];
        var known = (await unit.Batches.ListAsync(query => query.Select(review => review.BatchId), cancellationToken).ConfigureAwait(false)).ToHashSet();
        var missing = graded.Where(batch => !known.Contains(batch.BatchId)).ToList();

        if (missing.Count == 0)
        {
            return;
        }

        var offerings = await ReviewViews.OfferingsAsync(sender, missing.Select(batch => batch.CourseOfferingId).Distinct().ToList(), actor.UserId,
            cancellationToken).ConfigureAwait(false);

        foreach (var batch in missing.Where(batch => ReviewAccessRules.Allows(actor, offerings.GetValueOrDefault(batch.CourseOfferingId), ReviewCapability.View)))
        {
            await ReviewSync.EnsureAsync(unit, sender, batch.BatchId, cancellationToken).ConfigureAwait(false);
        }
    }
}
