using LE.Application.Contracts.Interfaces.Common;
using LE.Application.Features.Review.Common;
using LE.SharedKernel.Dtos.Common;
using LE.SharedKernel.Features.Review.Common.Dtos;
using LE.SharedKernel.Features.Review.SecondMarkings.Dtos;
using MediatR;

namespace LE.Application.Features.Review.SecondMarkings;

/// <summary>Finishes a script: close totals settle on the average, others wait for the markers to agree.</summary>
public sealed record FinishSecondMarkingCommand(ReviewActor Actor, Guid ScriptReviewId, ReviewChangeRequest Request)
    : IRequest<AppResponse<SecondMarkingDetailResponse>>, INoCacheInvalidation;
