using LE.Application.Contracts.Interfaces.Common;
using LE.Application.Features.Intake.Common;
using LE.SharedKernel.Dtos.Common;
using LE.SharedKernel.Features.Intake.Scripts.Dtos;
using MediatR;

namespace LE.Application.Features.Intake.Scripts;

/// <summary>Runs matching and extraction again for a script.</summary>
public sealed record ReprocessScriptCommand(IntakeActor Actor, Guid ScriptId) : IRequest<AppResponse<ScriptDetailResponse>>, ICacheInvalidatorRequest
{
    public IReadOnlyList<string> GroupVersionKeysToInvalidate => IntakeCache.Invalidation;
}
