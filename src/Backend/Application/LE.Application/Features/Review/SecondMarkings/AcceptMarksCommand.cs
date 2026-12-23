using LE.Application.Contracts.Interfaces.Common;
using LE.Application.Features.Review.Common;
using LE.SharedKernel.Dtos.Common;
using LE.SharedKernel.Features.Review.Common.Dtos;
using LE.SharedKernel.Features.Review.SecondMarkings.Dtos;
using MediatR;

namespace LE.Application.Features.Review.SecondMarkings;

/// <summary>Accepts the marks the other marker suggested.</summary>
public sealed record AcceptMarksCommand(ReviewActor Actor, Guid ScriptReviewId, ReviewChangeRequest Request)
    : IRequest<AppResponse<SecondMarkingDetailResponse>>, INoCacheInvalidation;
