using LE.Application.Contracts.Interfaces.Common;
using LE.Application.Features.Review.Common;
using LE.SharedKernel.Dtos.Common;
using LE.SharedKernel.Features.Review.Batches.Dtos;
using LE.SharedKernel.Features.Review.Common.Dtos;
using MediatR;

namespace LE.Application.Features.Review.Moderation;

/// <summary>Sends a fully approved batch to its moderator and locks the marks.</summary>
public sealed record SubmitBatchCommand(ReviewActor Actor, Guid BatchReviewId, ReviewChangeRequest Request)
    : IRequest<AppResponse<ReviewBatchDetailResponse>>, INoCacheInvalidation;
