using LE.Application.Contracts.Interfaces.Common;
using LE.Application.Features.Review.Common;
using LE.SharedKernel.Dtos.Common;
using LE.SharedKernel.Features.Review.Batches.Dtos;
using MediatR;

namespace LE.Application.Features.Review.Batches;

/// <summary>The batches the user may review. Creates reviews for batches graded before Review existed.</summary>
public sealed record GetReviewBatchesQuery(ReviewActor Actor) : IRequest<AppResponse<IReadOnlyList<ReviewBatchSummaryResponse>>>, IUncachedQuery
{
    string IUncachedQuery.CacheBypassReason => "Offering roles live in AcademicRegistry and marks change as people work, so reads stay live.";
}
