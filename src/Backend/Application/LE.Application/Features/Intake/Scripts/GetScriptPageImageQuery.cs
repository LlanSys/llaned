using LE.Application.Contracts.Interfaces.Common;
using LE.Application.Features.Intake.Common;
using LE.Application.Features.Intake.Contracts;
using LE.Application.Utilities;
using LE.SharedKernel.Dtos.Common;
using MediatR;

namespace LE.Application.Features.Intake.Scripts;

/// <summary>The rendered review image of one script page.</summary>
public sealed record GetScriptPageImageQuery(IntakeActor Actor, Guid ScriptId, int PageNumber) : IRequest<AppResponse<IntakeImageFile>>, ICachableRequest
{
    public string CacheGroup => IntakeCache.Group;
    public string Discriminator => "GetScriptPageImageQuery:" + CacheKeys.Discriminator(new { ScriptId, PageNumber });
    public string? CacheUserId => Actor.UserId;
    public bool IsVersioned => true;

    // Offering roles live in AcademicRegistry and script processing runs in the background, so reads stay live.
    public bool BypassCache => true;
}
