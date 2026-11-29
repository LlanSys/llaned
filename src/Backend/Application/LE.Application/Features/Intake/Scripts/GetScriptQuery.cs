using LE.Application.Contracts.Interfaces.Common;
using LE.Application.Features.Intake.Common;
using LE.Application.Utilities;
using LE.SharedKernel.Dtos.Common;
using LE.SharedKernel.Features.Intake.Scripts.Dtos;
using MediatR;

namespace LE.Application.Features.Intake.Scripts;

/// <summary>A script with its pages, matched student, answers and exceptions.</summary>
public sealed record GetScriptQuery(IntakeActor Actor, Guid ScriptId) : IRequest<AppResponse<ScriptDetailResponse>>, ICachableRequest
{
    public string CacheGroup => IntakeCache.Group;
    public string Discriminator => "GetScriptQuery:" + CacheKeys.Discriminator(new { ScriptId });
    public string? CacheUserId => Actor.UserId;
    public bool IsVersioned => true;

    // Offering roles live in AcademicRegistry and script processing runs in the background, so reads stay live.
    public bool BypassCache => true;
}
