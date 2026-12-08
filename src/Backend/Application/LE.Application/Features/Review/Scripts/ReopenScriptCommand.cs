using LE.Application.Contracts.Interfaces.Common;
using LE.Application.Features.Review.Common;
using LE.SharedKernel.Dtos.Common;
using LE.SharedKernel.Features.Review.Common.Dtos;
using LE.SharedKernel.Features.Review.Scripts.Dtos;
using MediatR;

namespace LE.Application.Features.Review.Scripts;

/// <summary>Makes an approved script editable again.</summary>
public sealed record ReopenScriptCommand(ReviewActor Actor, Guid ScriptReviewId, ReviewChangeRequest Request)
    : IRequest<AppResponse<ReviewScriptDetailResponse>>, INoCacheInvalidation;
