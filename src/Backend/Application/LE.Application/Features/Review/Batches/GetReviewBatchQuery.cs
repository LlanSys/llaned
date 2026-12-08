using LE.Application.Contracts.Interfaces.Common;
using LE.Application.Features.Review.Common;
using LE.SharedKernel.Dtos.Common;
using LE.SharedKernel.Features.Review.Batches.Dtos;
using MediatR;

namespace LE.Application.Features.Review.Batches;

/// <summary>One batch review, by its own id or its intake batch's id. Creates or updates the review first.</summary>
public sealed record GetReviewBatchQuery(ReviewActor Actor, Guid Id) : IRequest<AppResponse<ReviewBatchDetailResponse>>, IUncachedQuery
{
    string IUncachedQuery.CacheBypassReason => "Offering roles live in AcademicRegistry and marks change as people work, so reads stay live.";
}
