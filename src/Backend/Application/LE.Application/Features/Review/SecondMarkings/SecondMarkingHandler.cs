using LE.Application.Features.Review.Common;
using LE.Application.Features.Review.Contracts;
using LE.Domain.Features.Review.Batches.Entities;
using LE.Domain.Features.Review.Contracts;
using LE.Domain.Features.Review.SecondMarkings.Entities;
using LE.Domain.Features.Review.SecondMarkings.Enums;
using LE.SharedKernel.Dtos.Common;
using LE.SharedKernel.Features.AcademicRegistry.Offerings.Dtos;
using LE.SharedKernel.Features.Review.SecondMarkings.Dtos;
using MediatR;

namespace LE.Application.Features.Review.SecondMarkings;

/// <summary>
/// One script's second marking: marking it blind, agreeing marks and the third marker's decision. The row-level rule
/// says who may try; the batch says who the second and third markers are.
/// </summary>
internal sealed class SecondMarkingHandler(
    IReviewUnitOfWork unit,
    ISender sender,
    IReviewConfiguration configuration,
    IReviewRandom random,
    TimeProvider clock)
    : IRequestHandler<GetSecondMarkingQuery, AppResponse<SecondMarkingDetailResponse>>,
        IRequestHandler<SaveSecondMarkCommand, AppResponse<SecondMarkingDetailResponse>>,
        IRequestHandler<FinishSecondMarkingCommand, AppResponse<SecondMarkingDetailResponse>>,
        IRequestHandler<ProposeMarksCommand, AppResponse<SecondMarkingDetailResponse>>,
        IRequestHandler<AcceptMarksCommand, AppResponse<SecondMarkingDetailResponse>>,
        IRequestHandler<SendToThirdMarkerCommand, AppResponse<SecondMarkingDetailResponse>>,
        IRequestHandler<DecideMarksCommand, AppResponse<SecondMarkingDetailResponse>>
{
    private const string NotChosen = "This script is not being second marked.";

    public async Task<AppResponse<SecondMarkingDetailResponse>> Handle(GetSecondMarkingQuery request, CancellationToken cancellationToken)
    {
        var (script, review, offering, problem) = await ReviewViews.LoadScriptAsync(unit, sender, request.Actor, request.ScriptReviewId,
            ReviewCapability.View, cancellationToken).ConfigureAwait(false);

        if (problem is not null)
        {
            return AppResponses.Failure<SecondMarkingDetailResponse>(problem);
        }

        var marking = await unit.SecondMarkings.LoadForScriptAsync(script!.Id, cancellationToken).ConfigureAwait(false);

        return marking is null
            ? AppResponses.NotFound<SecondMarkingDetailResponse>(NotChosen)
            : AppResponses.Success(await SecondMarkingViews.DetailAsync(unit, sender, review!, script, marking, offering, request.Actor, cancellationToken)
                .ConfigureAwait(false));
    }

    public Task<AppResponse<SecondMarkingDetailResponse>> Handle(SaveSecondMarkCommand request, CancellationToken cancellationToken)
    {
        return ChangeAsync(request.Actor, request.ScriptReviewId, request.Request.RowVersion, "Saved.", (review, marking, _, _) =>
        {
            review.RecordSecondMarkSaved(request.Actor.UserId);
            marking.SaveMark(request.AnswerReviewId, request.Request.Mark, request.Request.Comment);
        }, isStep: false, cancellationToken);
    }

    public Task<AppResponse<SecondMarkingDetailResponse>> Handle(FinishSecondMarkingCommand request, CancellationToken cancellationToken)
    {
        return ChangeAsync(request.Actor, request.ScriptReviewId, request.Request.RowVersion, "Script finished.", (review, marking, _, now) =>
        {
            review.EnsureSecondMarker(request.Actor.UserId);
            marking.Finish(request.Actor.UserId, now);
        }, isStep: true, cancellationToken);
    }

    public Task<AppResponse<SecondMarkingDetailResponse>> Handle(ProposeMarksCommand request, CancellationToken cancellationToken)
    {
        return ChangeAsync(request.Actor, request.ScriptReviewId, request.Request.RowVersion, "Marks suggested.", (review, marking, offering, _) =>
        {
            marking.Propose(Side(review, marking, offering, request.Actor), Marks(request.Request), request.Request.Reason);
        }, isStep: true, cancellationToken);
    }

    public Task<AppResponse<SecondMarkingDetailResponse>> Handle(AcceptMarksCommand request, CancellationToken cancellationToken)
    {
        return ChangeAsync(request.Actor, request.ScriptReviewId, request.Request.RowVersion, "Marks agreed.", (review, marking, offering, now) =>
        {
            marking.Accept(Side(review, marking, offering, request.Actor), request.Actor.UserId, now);
        }, isStep: true, cancellationToken);
    }

    public Task<AppResponse<SecondMarkingDetailResponse>> Handle(SendToThirdMarkerCommand request, CancellationToken cancellationToken)
    {
        return ChangeAsync(request.Actor, request.ScriptReviewId, request.Request.RowVersion, "Sent to the third marker.", (review, marking, offering, _) =>
        {
            Side(review, marking, offering, request.Actor);
            review.EnsureCanSendToThirdMarker(marking);
            marking.SendToThirdMarker(request.Request.Comment);
        }, isStep: true, cancellationToken);
    }

    public Task<AppResponse<SecondMarkingDetailResponse>> Handle(DecideMarksCommand request, CancellationToken cancellationToken)
    {
        return ChangeAsync(request.Actor, request.ScriptReviewId, request.Request.RowVersion, "Marks decided.", (review, marking, _, now) =>
        {
            review.EnsureThirdMarker(request.Actor.UserId);
            marking.Decide(request.Actor.UserId, Marks(request.Request), request.Request.Reason, now);
        }, isStep: true, cancellationToken);
    }

    private static MarkingSide Side(BatchReview review, SecondMarking marking, OfferingAccessResponse? offering, ReviewActor actor)
    {
        var side = review.EnsureSide(actor.UserId, marking);
        return SecondMarkingViews.SideOf(review, offering, actor, marking) ?? throw new Domain.Features.Review.Common.ReviewSeparationException(
            side == MarkingSide.First ? "Only the course's lead or assistant lecturer can agree these marks." : "You can no longer mark this course.");
    }

    private static Dictionary<Guid, decimal> Marks(SettleMarksRequest request)
    {
        return request.Marks.ToDictionary(mark => mark.AnswerId, mark => mark.Mark);
    }

    /// <summary>
    /// Runs one change. A step is written to the history, puts settled marks on the script and moves the batch to
    /// moderation when it was the last; saving a mark is not a step.
    /// </summary>
    private Task<AppResponse<SecondMarkingDetailResponse>> ChangeAsync(
        ReviewActor actor,
        Guid scriptReviewId,
        string rowVersion,
        string message,
        Action<BatchReview, SecondMarking, OfferingAccessResponse?, DateTimeOffset> change,
        bool isStep,
        CancellationToken cancellationToken)
    {
        return ReviewOutcome.RunAsync(async () =>
        {
            var (script, review, offering, problem) = await ReviewViews.LoadScriptAsync(unit, sender, actor, scriptReviewId, ReviewCapability.SecondMark,
                cancellationToken).ConfigureAwait(false);

            if (problem is not null)
            {
                return AppResponses.Failure<SecondMarkingDetailResponse>(problem);
            }

            var markings = await unit.SecondMarkings.LoadForBatchAsync(review!.Id, cancellationToken).ConfigureAwait(false);
            var marking = markings.FirstOrDefault(item => item.ScriptReviewId == script!.Id);

            if (marking is null)
            {
                return AppResponses.NotFound<SecondMarkingDetailResponse>(NotChosen);
            }

            ReviewOutcome.EnsureVersion(marking, rowVersion);
            var now = clock.GetUtcNow();
            change(review, marking, offering, now);

            if (isStep)
            {
                var scripts = await unit.Scripts.LoadForBatchAsync(review.Id, cancellationToken).ConfigureAwait(false);
                review.RecordSecondMarking(actor.UserId, marking, scripts, markings, configuration.PassMarkPercent, random.Next, now);
            }

            await unit.SaveAsync(cancellationToken).ConfigureAwait(false);
            await unit.PublishCommittedEventsAsync(cancellationToken).ConfigureAwait(false);
            return AppResponses.Success(message, await SecondMarkingViews.DetailAsync(unit, sender, review, script!, marking, offering, actor, cancellationToken)
                .ConfigureAwait(false));
        });
    }
}
