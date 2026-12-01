using LE.Application.Contracts.Interfaces.Common;
using LE.Application.Features.Grading.Common;
using LE.Application.Utilities;
using LE.SharedKernel.Dtos.Common;
using LE.SharedKernel.Features.Grading.Scripts.Dtos;
using MediatR;

namespace LE.Application.Features.Grading.Scripts;

/// <summary>One script grade with its answers, criterion scores, reasons, page references and audit.</summary>
public sealed record GetScriptGradeQuery(GradingActor Actor, Guid ScriptGradeId) : IRequest<AppResponse<ScriptGradeDetailResponse>>, ICachableRequest
{
    public string CacheGroup => GradingCache.Group;
    public string Discriminator => "GetScriptGradeQuery:" + CacheKeys.Discriminator(new { ScriptGradeId });
    public string? CacheUserId => Actor.UserId;
    public bool IsVersioned => true;

    // Offering roles live in AcademicRegistry and grading runs in the background, so reads stay live.
    public bool BypassCache => true;
}
