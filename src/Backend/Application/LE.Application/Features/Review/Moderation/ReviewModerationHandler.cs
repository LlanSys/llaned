using LE.Application.Features.Intake.Grading;
using LE.Application.Features.Review.Common;
using LE.Application.Features.Review.Contracts;
using LE.Domain.Features.Review.Batches.Entities;
using LE.Domain.Features.Review.Batches.Enums;
using LE.Domain.Features.Review.Common;
using LE.Domain.Features.Review.Contracts;
using LE.Domain.Features.Review.Scripts.Entities;
using LE.SharedKernel.Dtos.Common;
using LE.SharedKernel.Features.Review.Batches.Dtos;
using MediatR;

namespace LE.Application.Features.Review.Moderation;

/// <summary>
/// Submitting, moderating, releasing and reopening. The row-level rule says who may try; the batch itself refuses
/// anyone who helped mark it.
/// </summary>
internal sealed class ReviewModerationHandler(
    IReviewUnitOfWork unit,
    ISender sender,
    IReviewConfiguration configuration,
    IReviewRandom random,
    TimeProvider clock)
    : IRequestHandler<SubmitBatchCommand, AppResponse<ReviewBatchDetailResponse>>,
        IRequestHandler<AddToSampleCommand, AppResponse<ReviewBatchDetailResponse>>,
        IRequestHandler<RecordVerdictCommand, AppResponse<ReviewBatchDetailResponse>>,
        IRequestHandler<AcceptBatchCommand, AppResponse<ReviewBatchDetailResponse>>,
        IRequestHandler<ReturnBatchCommand, AppResponse<ReviewBatchDetailResponse>>,
        IRequestHandler<ReleaseMarksCommand, AppResponse<ReviewBatchDetailResponse>>,
        IRequestHandler<ReopenBatchCommand, AppResponse<ReviewBatchDetailResponse>>
{
    public Task<AppResponse<ReviewBatchDetailResponse>> Handle(SubmitBatchCommand request, CancellationToken cancellationToken)
    {
        return ChangeAsync(request.Actor, request.BatchReviewId, request.Request.RowVersion, ReviewCapability.Mark, SentMessage, async (loaded, now) =>
        {
            // Scripts that arrived since the lecturer looked must be reviewed first.
            var review = await ReviewSync.EnsureAsync(unit, sender, loaded.BatchId, cancellationToken).ConfigureAwait(false) ?? loaded;
            var batch = (await sender.Send(new GetScriptsForGradingQuery(review.BatchId, []), cancellationToken).ConfigureAwait(false)).Data;

            if (batch is null || !ReviewSync.IsIntakeFinished(batch))
            {
                throw new ReviewRuleException("Some scripts in this batch are still being taken in.");
            }

            var scripts = await unit.Scripts.LoadForBatchAsync(review.Id, cancellationToken).ConfigureAwait(false);
            var markings = await unit.SecondMarkings.LoadForBatchAsync(review.Id, cancellationToken).ConfigureAwait(false);

            foreach (var added in review.Submit(request.Actor.UserId, scripts, configuration.PassMarkPercent, random.Next, now, markings))
            {
                await unit.SecondMarkings.CreateAsync(added, cancellationToken).ConfigureAwait(false);
            }

            return review;
        }, cancellationToken);
    }

    public Task<AppResponse<ReviewBatchDetailResponse>> Handle(AddToSampleCommand request, CancellationToken cancellationToken)
    {
        return ChangeAsync(request.Actor, request.BatchReviewId, request.Request.RowVersion, ReviewCapability.Moderate, _ => "Added to the sample.", async (review, now) =>
        {
            var script = await ScriptAsync(review, request.Request.ScriptId, cancellationToken).ConfigureAwait(false);
            review.AddToSample(request.Actor.UserId, script, now);
            return review;
        }, cancellationToken);
    }

    public Task<AppResponse<ReviewBatchDetailResponse>> Handle(RecordVerdictCommand request, CancellationToken cancellationToken)
    {
        return ChangeAsync(request.Actor, request.BatchReviewId, request.Request.RowVersion, ReviewCapability.Moderate, _ => "Saved.", async (review, now) =>
        {
            var verdict = request.Request.Verdict == nameof(ModerationVerdict.Agree) ? ModerationVerdict.Agree : ModerationVerdict.Query;
            var script = await ScriptAsync(review, request.Request.ScriptId, cancellationToken).ConfigureAwait(false);
            review.RecordVerdict(request.Actor.UserId, script, verdict, request.Request.Comment, now);
            return review;
        }, cancellationToken);
    }

    public Task<AppResponse<ReviewBatchDetailResponse>> Handle(AcceptBatchCommand request, CancellationToken cancellationToken)
    {
        return ChangeAsync(request.Actor, request.BatchReviewId, request.Request.RowVersion, ReviewCapability.Moderate, _ => "Marks accepted.", (review, now) =>
        {
            review.Accept(request.Actor.UserId, now);
            return Task.FromResult(review);
        }, cancellationToken);
    }

    public Task<AppResponse<ReviewBatchDetailResponse>> Handle(ReturnBatchCommand request, CancellationToken cancellationToken)
    {
        return ChangeAsync(request.Actor, request.BatchReviewId, request.Request.RowVersion, ReviewCapability.Moderate, _ => "Batch returned.", async (review, now) =>
        {
            var scripts = await unit.Scripts.LoadForBatchAsync(review.Id, cancellationToken).ConfigureAwait(false);
            review.Return(request.Actor.UserId, request.Request.Comment, scripts, now);
            return review;
        }, cancellationToken);
    }

    public Task<AppResponse<ReviewBatchDetailResponse>> Handle(ReleaseMarksCommand request, CancellationToken cancellationToken)
    {
        return ChangeAsync(request.Actor, request.BatchReviewId, request.Request.RowVersion, ReviewCapability.Release, _ => "Marks released.", (review, now) =>
        {
            review.Release(request.Actor.UserId, now);
            return Task.FromResult(review);
        }, cancellationToken);
    }

    public Task<AppResponse<ReviewBatchDetailResponse>> Handle(ReopenBatchCommand request, CancellationToken cancellationToken)
    {
        return ChangeAsync(request.Actor, request.BatchReviewId, request.Request.RowVersion, ReviewCapability.Reopen, _ => "Batch reopened.", async (review, now) =>
        {
            var scripts = await unit.Scripts.LoadForBatchAsync(review.Id, cancellationToken).ConfigureAwait(false);
            var markings = await unit.SecondMarkings.LoadForBatchAsync(review.Id, cancellationToken).ConfigureAwait(false);
            review.Reopen(request.Actor.UserId, request.Request.Comment, scripts, now, markings);
            return review;
        }, cancellationToken);
    }

    private static string SentMessage(BatchReview review)
    {
        return review.Status == BatchReviewStatus.InSecondMarking ? "Sent for second marking." : "Sent for moderation.";
    }

    private async Task<ScriptReview> ScriptAsync(BatchReview review, Guid scriptReviewId, CancellationToken cancellationToken)
    {
        var script = await unit.Scripts.LoadAsync(scriptReviewId, cancellationToken).ConfigureAwait(false);
        return script is not null && script.BatchReviewId == review.Id ? script : throw new ReviewRuleException(ReviewViews.ScriptNotFound);
    }

    private Task<AppResponse<ReviewBatchDetailResponse>> ChangeAsync(
        ReviewActor actor,
        Guid batchReviewId,
        string rowVersion,
        ReviewCapability capability,
        Func<BatchReview, string> message,
        Func<BatchReview, DateTimeOffset, Task<BatchReview>> change,
        CancellationToken cancellationToken)
    {
        return ReviewOutcome.RunAsync(async () =>
        {
            var (review, offering, problem) = await ReviewViews.LoadBatchAsync(unit, sender, actor, batchReviewId, capability, cancellationToken)
                .ConfigureAwait(false);

            if (problem is not null)
            {
                return AppResponses.Failure<ReviewBatchDetailResponse>(problem);
            }

            ReviewOutcome.EnsureVersion(review!, rowVersion);
            var changed = await change(review!, clock.GetUtcNow()).ConfigureAwait(false);
            await unit.SaveAsync(cancellationToken).ConfigureAwait(false);
            await unit.PublishCommittedEventsAsync(cancellationToken).ConfigureAwait(false);

            return AppResponses.Success(message(changed), await ReviewViews.BatchDetailAsync(unit, sender, changed, offering, actor, cancellationToken)
                .ConfigureAwait(false));
        });
    }
}
