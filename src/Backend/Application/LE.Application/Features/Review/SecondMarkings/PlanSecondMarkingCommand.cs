using LE.Application.Contracts.Interfaces.Common;
using LE.Application.Features.Review.Common;
using LE.SharedKernel.Dtos.Common;
using LE.SharedKernel.Features.Review.Batches.Dtos;
using LE.SharedKernel.Features.Review.SecondMarkings.Dtos;
using MediatR;

namespace LE.Application.Features.Review.SecondMarkings;

/// <summary>Sets up second marking for an exam: this batch, its other batches not yet in moderation, and later ones.</summary>
public sealed record PlanSecondMarkingCommand(ReviewActor Actor, Guid BatchReviewId, PlanSecondMarkingRequest Request)
    : IRequest<AppResponse<ReviewBatchDetailResponse>>, INoCacheInvalidation;
