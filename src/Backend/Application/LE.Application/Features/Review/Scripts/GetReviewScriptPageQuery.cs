using LE.Application.Contracts.Interfaces.Common;
using LE.Application.Features.Grading.Contracts;
using LE.Application.Features.Review.Common;
using LE.SharedKernel.Dtos.Common;
using MediatR;

namespace LE.Application.Features.Review.Scripts;

/// <summary>A page image of a script, behind Review's own access check.</summary>
public sealed record GetReviewScriptPageQuery(ReviewActor Actor, Guid ScriptReviewId, int PageNumber) : IRequest<AppResponse<GradingImageFile>>, IUncachedQuery
{
    string IUncachedQuery.CacheBypassReason => "Page images are access-controlled student work.";
}
