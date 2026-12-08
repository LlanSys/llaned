using LE.Application.Contracts.Interfaces.Common;
using LE.Application.Features.Review.Common;
using LE.SharedKernel.Dtos.Common;
using LE.SharedKernel.Features.Review.Scripts.Dtos;
using MediatR;

namespace LE.Application.Features.Review.Scripts;

/// <summary>Saves the lecturer's mark, reason and comment for one answer.</summary>
public sealed record SaveAnswerCommand(ReviewActor Actor, Guid ScriptReviewId, Guid AnswerReviewId, SaveAnswerRequest Request)
    : IRequest<AppResponse<ReviewScriptDetailResponse>>, INoCacheInvalidation;
