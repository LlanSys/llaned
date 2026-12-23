using LE.Application.Contracts.Interfaces.Common;
using LE.Application.Features.Review.Common;
using LE.SharedKernel.Dtos.Common;
using LE.SharedKernel.Features.Review.SecondMarkings.Dtos;
using MediatR;

namespace LE.Application.Features.Review.SecondMarkings;

/// <summary>Saves the second marker's mark for one answer. Nobody else sees it until they finish the script.</summary>
public sealed record SaveSecondMarkCommand(ReviewActor Actor, Guid ScriptReviewId, Guid AnswerReviewId, SaveSecondMarkRequest Request)
    : IRequest<AppResponse<SecondMarkingDetailResponse>>, INoCacheInvalidation;
