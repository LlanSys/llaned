using LE.Application.Contracts.Interfaces.Common;
using LE.Application.Features.Review.Common;
using LE.SharedKernel.Dtos.Common;
using LE.SharedKernel.Features.Review.Batches.Dtos;
using LE.SharedKernel.Features.Review.Common.Dtos;
using MediatR;

namespace LE.Application.Features.Review.Moderation;

/// <summary>Returns a batch to its lecturers with a comment and unlocks the marks.</summary>
public sealed record ReturnBatchCommand(ReviewActor Actor, Guid BatchReviewId, ReviewCommentRequest Request)
    : IRequest<AppResponse<ReviewBatchDetailResponse>>, INoCacheInvalidation;
