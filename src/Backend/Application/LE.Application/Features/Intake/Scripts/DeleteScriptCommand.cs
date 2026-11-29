using LE.Application.Contracts.Interfaces.Common;
using LE.Application.Features.Intake.Common;
using LE.SharedKernel.Dtos.Common;
using MediatR;

namespace LE.Application.Features.Intake.Scripts;

/// <summary>Removes a script and its stored files while the batch is still open.</summary>
public sealed record DeleteScriptCommand(IntakeActor Actor, Guid BatchId, Guid ScriptId) : IRequest<AppResponse<bool>>, ICacheInvalidatorRequest
{
    public IReadOnlyList<string> GroupVersionKeysToInvalidate => IntakeCache.Invalidation;
}
