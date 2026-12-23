using LE.Application.Contracts.Interfaces.Common;
using LE.Application.Features.Review.Common;
using LE.SharedKernel.Dtos.Common;
using LE.SharedKernel.Features.Review.SecondMarkings.Dtos;
using MediatR;

namespace LE.Application.Features.Review.SecondMarkings;

/// <summary>One marker suggests marks for the other to accept.</summary>
public sealed record ProposeMarksCommand(ReviewActor Actor, Guid ScriptReviewId, SettleMarksRequest Request)
    : IRequest<AppResponse<SecondMarkingDetailResponse>>, INoCacheInvalidation;
