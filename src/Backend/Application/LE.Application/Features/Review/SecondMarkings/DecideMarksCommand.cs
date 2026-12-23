using LE.Application.Contracts.Interfaces.Common;
using LE.Application.Features.Review.Common;
using LE.SharedKernel.Dtos.Common;
using LE.SharedKernel.Features.Review.SecondMarkings.Dtos;
using MediatR;

namespace LE.Application.Features.Review.SecondMarkings;

/// <summary>The third marker's decision, which is final for the script.</summary>
public sealed record DecideMarksCommand(ReviewActor Actor, Guid ScriptReviewId, SettleMarksRequest Request)
    : IRequest<AppResponse<SecondMarkingDetailResponse>>, INoCacheInvalidation;
