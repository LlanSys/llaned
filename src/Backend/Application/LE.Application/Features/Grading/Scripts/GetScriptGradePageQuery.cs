using LE.Application.Contracts.Interfaces.Common;
using LE.Application.Features.Grading.Common;
using LE.Application.Utilities;
using LE.SharedKernel.Dtos.Common;
using LE.Application.Features.Grading.Contracts;
using MediatR;

namespace LE.Application.Features.Grading.Scripts;

/// <summary>One page image of a graded script, as the model saw it.</summary>
public sealed record GetScriptGradePageQuery(GradingActor Actor, Guid ScriptGradeId, int PageNumber) : IRequest<AppResponse<GradingImageFile>>, ICachableRequest
{
    public string CacheGroup => GradingCache.Group;
    public string Discriminator => "GetScriptGradePageQuery:" + CacheKeys.Discriminator(new { ScriptGradeId, PageNumber });
    public string? CacheUserId => Actor.UserId;
    public bool IsVersioned => true;

    // Offering roles live in AcademicRegistry and grading runs in the background, so reads stay live.
    public bool BypassCache => true;
}
