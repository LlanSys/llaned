using LE.Application.Contracts.Interfaces.Common;
using LE.SharedKernel.Dtos.Common;
using MediatR;

namespace LE.Application.Features.Grading.Review;

/// <summary>Named Grading read for Review: every batch with a finished grading run, including runs from before Review existed.</summary>
public sealed record GetGradedBatchesForReviewQuery : IRequest<AppResponse<IReadOnlyList<GradedBatchForReview>>>, IUncachedQuery
{
    string IUncachedQuery.CacheBypassReason => "Runs finish in the background and open reviews, so reads stay live.";
}
