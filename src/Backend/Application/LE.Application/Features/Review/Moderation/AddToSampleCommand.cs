using LE.Application.Contracts.Interfaces.Common;
using LE.Application.Features.Review.Common;
using LE.SharedKernel.Dtos.Common;
using LE.SharedKernel.Features.Review.Batches.Dtos;
using MediatR;

namespace LE.Application.Features.Review.Moderation;

/// <summary>Adds a script to the moderator's sample.</summary>
public sealed record AddToSampleCommand(ReviewActor Actor, Guid BatchReviewId, AddToSampleRequest Request)
    : IRequest<AppResponse<ReviewBatchDetailResponse>>, INoCacheInvalidation;
