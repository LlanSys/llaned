using LE.Application.Contracts.Interfaces.Common;
using LE.Application.Features.Review.Common;
using LE.SharedKernel.Dtos.Common;
using LE.SharedKernel.Features.Review.Batches.Dtos;
using LE.SharedKernel.Features.Review.Common.Dtos;
using MediatR;

namespace LE.Application.Features.Review.Moderation;

/// <summary>Accepts a batch whose whole sample was agreed, making its marks final.</summary>
public sealed record AcceptBatchCommand(ReviewActor Actor, Guid BatchReviewId, ReviewChangeRequest Request)
    : IRequest<AppResponse<ReviewBatchDetailResponse>>, INoCacheInvalidation;
