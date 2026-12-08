using LE.Application.Contracts.Interfaces.Common;
using LE.Application.Features.Review.Common;
using LE.SharedKernel.Dtos.Common;
using LE.SharedKernel.Features.Review.Batches.Dtos;
using LE.SharedKernel.Features.Review.Common.Dtos;
using MediatR;

namespace LE.Application.Features.Review.Moderation;

/// <summary>Lets students see the final marks.</summary>
public sealed record ReleaseMarksCommand(ReviewActor Actor, Guid BatchReviewId, ReviewChangeRequest Request)
    : IRequest<AppResponse<ReviewBatchDetailResponse>>, INoCacheInvalidation;
