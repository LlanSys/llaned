using LE.Application.Contracts.Interfaces.Common;
using LE.Application.Features.Intake.Common;
using LE.Application.Utilities;
using LE.SharedKernel.Dtos.Common;
using MediatR;

namespace LE.Application.Features.Intake.Grading;

/// <summary>
/// Named Intake operation for Grading: batches that are ready for grading, without their scripts, optionally limited
/// to some offerings. Callers apply their own row-level rules. Always live, never cached.
/// </summary>
public sealed record GetReadyBatchesForGradingQuery(IReadOnlyCollection<Guid>? OfferingIds = null)
    : IRequest<AppResponse<IReadOnlyList<BatchForGrading>>>, ICachableRequest
{
    public string CacheGroup => IntakeCache.Group;
    public string Discriminator => "grading-batches:" + CacheKeys.Discriminator(new { OfferingIds });
    public string? CacheUserId => null;
    public bool IsVersioned => true;
    public bool BypassCache => true;
}
