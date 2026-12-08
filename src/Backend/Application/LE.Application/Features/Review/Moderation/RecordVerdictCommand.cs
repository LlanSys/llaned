using LE.Application.Contracts.Interfaces.Common;
using LE.Application.Features.Review.Common;
using LE.SharedKernel.Dtos.Common;
using LE.SharedKernel.Features.Review.Batches.Dtos;
using MediatR;

namespace LE.Application.Features.Review.Moderation;

/// <summary>Records the moderator's verdict on one sampled script.</summary>
public sealed record RecordVerdictCommand(ReviewActor Actor, Guid BatchReviewId, RecordVerdictRequest Request)
    : IRequest<AppResponse<ReviewBatchDetailResponse>>, INoCacheInvalidation;
