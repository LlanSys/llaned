using LE.Application.Contracts.Interfaces.Common;
using LE.Application.Features.Intake.Common;
using LE.Application.Utilities;
using LE.SharedKernel.Dtos.Common;
using MediatR;

namespace LE.Application.Features.Intake.Grading;

/// <summary>
/// Named Intake operation for Grading: one batch with its Ready, matched scripts (optionally only the named ones).
/// It is a system read with no row-level check; Grading applies its own rules. Always live, never cached.
/// </summary>
public sealed record GetScriptsForGradingQuery(Guid BatchId, IReadOnlyCollection<Guid>? ScriptIds = null)
    : IRequest<AppResponse<BatchForGrading>>, ICachableRequest
{
    public string CacheGroup => IntakeCache.Group;
    public string Discriminator => "grading-scripts:" + CacheKeys.Discriminator(new { BatchId, ScriptIds });
    public string? CacheUserId => null;
    public bool IsVersioned => true;
    public bool BypassCache => true;
}
