using LE.Application.Contracts.Interfaces.Common;
using LE.Application.Features.Review.Common;
using LE.SharedKernel.Dtos.Common;
using LE.SharedKernel.Features.Review.Batches.Dtos;
using LE.SharedKernel.Features.Review.Common.Dtos;
using MediatR;

namespace LE.Application.Features.Review.Moderation;

/// <summary>Puts a locked batch back to reviewing with a reason, hiding any released marks.</summary>
public sealed record ReopenBatchCommand(ReviewActor Actor, Guid BatchReviewId, ReviewCommentRequest Request)
    : IRequest<AppResponse<ReviewBatchDetailResponse>>, INoCacheInvalidation;
