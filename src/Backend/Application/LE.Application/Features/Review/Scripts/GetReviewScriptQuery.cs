using LE.Application.Contracts.Interfaces.Common;
using LE.Application.Features.Review.Common;
using LE.SharedKernel.Dtos.Common;
using LE.SharedKernel.Features.Review.Scripts.Dtos;
using MediatR;

namespace LE.Application.Features.Review.Scripts;

/// <summary>One script's marks beside what grading read and suggested.</summary>
public sealed record GetReviewScriptQuery(ReviewActor Actor, Guid ScriptReviewId) : IRequest<AppResponse<ReviewScriptDetailResponse>>, IUncachedQuery
{
    string IUncachedQuery.CacheBypassReason => "Offering roles live in AcademicRegistry and marks change as people work, so reads stay live.";
}
