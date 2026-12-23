using LE.Application.Features.AcademicRegistry.Offerings;
using LE.Application.Features.Review.Common;
using LE.Domain.Features.Review.Batches.Entities;
using LE.Domain.Features.Review.Batches.Enums;
using LE.Domain.Features.Review.Common;
using LE.Domain.Features.Review.Contracts;
using LE.SharedKernel.Dtos.Common;
using LE.SharedKernel.Features.AcademicRegistry.Offerings.Dtos;
using LE.SharedKernel.Features.Review.Batches.Dtos;
using LE.SharedKernel.Features.Review.SecondMarkings.Dtos;
using MediatR;

namespace LE.Application.Features.Review.SecondMarkings;

/// <summary>The lead's choice of whether an exam is second marked, which scripts, and by whom.</summary>
internal sealed class SecondMarkingPlanHandler(IReviewUnitOfWork unit, ISender sender, TimeProvider clock)
    : IRequestHandler<GetSecondMarkerCandidatesQuery, AppResponse<IReadOnlyList<SecondMarkerCandidateResponse>>>,
        IRequestHandler<PlanSecondMarkingCommand, AppResponse<ReviewBatchDetailResponse>>
{
    public async Task<AppResponse<IReadOnlyList<SecondMarkerCandidateResponse>>> Handle(GetSecondMarkerCandidatesQuery request, CancellationToken cancellationToken)
    {
        var (review, _, problem) = await ReviewViews.LoadBatchAsync(unit, sender, request.Actor, request.BatchReviewId, ReviewCapability.PlanSecondMarking,
            cancellationToken).ConfigureAwait(false);

        if (problem is not null)
        {
            return AppResponses.Failure<IReadOnlyList<SecondMarkerCandidateResponse>>(problem);
        }

        var lecturers = await LecturersAsync(review!, cancellationToken).ConfigureAwait(false);
        IReadOnlyList<SecondMarkerCandidateResponse> candidates = lecturers.Select(lecturer => new SecondMarkerCandidateResponse(lecturer.UserId, lecturer.Role,
            review!.MarkedFirst(lecturer.UserId))).ToList();

        return AppResponses.Success(candidates);
    }

    public Task<AppResponse<ReviewBatchDetailResponse>> Handle(PlanSecondMarkingCommand request, CancellationToken cancellationToken)
    {
        return ReviewOutcome.RunAsync(async () =>
        {
            var (review, offering, problem) = await ReviewViews.LoadBatchAsync(unit, sender, request.Actor, request.BatchReviewId,
                ReviewCapability.PlanSecondMarking, cancellationToken).ConfigureAwait(false);

            if (problem is not null)
            {
                return AppResponses.Failure<ReviewBatchDetailResponse>(problem);
            }

            ReviewOutcome.EnsureVersion(review!, request.Request.RowVersion);
            var scope = Enum.Parse<SecondMarkingScope>(request.Request.Scope);
            await EnsureLecturersAsync(review!, scope, request.Request, cancellationToken).ConfigureAwait(false);

            foreach (var batch in await BatchesOfExamAsync(review!, scope, request.Request.TolerancePercent, cancellationToken).ConfigureAwait(false))
            {
                var markings = await unit.SecondMarkings.LoadForBatchAsync(batch.Id, cancellationToken).ConfigureAwait(false);
                batch.PlanSecondMarking(request.Actor.UserId, scope, request.Request.TolerancePercent, request.Request.SecondMarkerId,
                    request.Request.ThirdMarkerId, markings, clock.GetUtcNow());
            }

            await unit.SaveAsync(cancellationToken).ConfigureAwait(false);
            return AppResponses.Success("Second marking saved.", await ReviewViews.BatchDetailAsync(unit, sender, review!, offering, request.Actor,
                cancellationToken).ConfigureAwait(false));
        });
    }

    /// <summary>
    /// The chosen batch and the exam's others the same choice can still reach. A batch already being second marked only
    /// takes new markers, so it is left alone when anything else changes.
    /// </summary>
    private async Task<IReadOnlyList<BatchReview>> BatchesOfExamAsync(BatchReview review, SecondMarkingScope scope, decimal tolerance, CancellationToken cancellationToken)
    {
        var otherIds = await unit.Batches.ListAsync(query => query.Where(item => item.ExamId == review.ExamId && item.Id != review.Id
            && item.CourseOfferingId == review.CourseOfferingId
            && (item.Status == BatchReviewStatus.Reviewing || item.Status == BatchReviewStatus.Returned
                || (item.Status == BatchReviewStatus.InSecondMarking && item.SecondMarkingScope == scope && item.SecondMarkingTolerance == tolerance)))
            .Select(item => item.Id), cancellationToken).ConfigureAwait(false);

        var batches = new List<BatchReview> { review };

        foreach (var id in otherIds)
        {
            if (await unit.Batches.LoadAsync(id, cancellationToken).ConfigureAwait(false) is { } other)
            {
                batches.Add(other);
            }
        }

        return batches;
    }

    private async Task EnsureLecturersAsync(BatchReview review, SecondMarkingScope scope, PlanSecondMarkingRequest request, CancellationToken cancellationToken)
    {
        if (scope == SecondMarkingScope.Off)
        {
            return;
        }

        var known = (await LecturersAsync(review, cancellationToken).ConfigureAwait(false)).Select(lecturer => lecturer.UserId)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        foreach (var userId in new[] { request.SecondMarkerId, request.ThirdMarkerId }.Where(id => !string.IsNullOrWhiteSpace(id)))
        {
            if (!known.Contains(userId!.Trim()))
            {
                throw new ReviewRuleException("Second and third markers must be lecturers on this course.");
            }
        }
    }

    private async Task<IReadOnlyList<OfferingLecturerResponse>> LecturersAsync(BatchReview review, CancellationToken cancellationToken)
    {
        return (await sender.Send(new GetOfferingLecturersQuery(review.CourseOfferingId), cancellationToken).ConfigureAwait(false)).Data ?? [];
    }
}
