using LE.Application.Contracts.Interfaces.Common;
using LE.Application.Features.Intake.Common;
using LE.Application.Features.Intake.Contracts;
using LE.Application.Utilities;
using LE.SharedKernel.Dtos.Common;
using MediatR;

namespace LE.Application.Features.Intake.Scripts;

/// <summary>The rendered review image of one script page.</summary>
public sealed record GetScriptPageImageQuery(IntakeActor Actor, Guid ScriptId, int PageNumber) : IRequest<AppResponse<IntakeImageFile>>, IUncachedQuery
{
    string IUncachedQuery.CacheBypassReason => "Script page images are access-controlled student work and must never be cached.";
}
