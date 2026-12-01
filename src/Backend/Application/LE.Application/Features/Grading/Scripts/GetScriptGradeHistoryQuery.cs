using LE.Application.Contracts.Interfaces.Common;
using LE.Application.Features.Grading.Common;
using LE.Application.Utilities;
using LE.SharedKernel.Dtos.Common;
using LE.SharedKernel.Features.Grading.Scripts.Dtos;
using MediatR;

namespace LE.Application.Features.Grading.Scripts;

/// <summary>Every grade a script has had, newest first; only one per scheme version is current.</summary>
public sealed record GetScriptGradeHistoryQuery(GradingActor Actor, Guid ScriptId) : IRequest<AppResponse<IReadOnlyList<ScriptGradeSummaryResponse>>>, ICachableRequest
{
    public string CacheGroup => GradingCache.Group;
    public string Discriminator => "GetScriptGradeHistoryQuery:" + CacheKeys.Discriminator(new { ScriptId });
    public string? CacheUserId => Actor.UserId;
    public bool IsVersioned => true;

    // Offering roles live in AcademicRegistry and grading runs in the background, so reads stay live.
    public bool BypassCache => true;
}
