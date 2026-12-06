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
    : IRequest<AppResponse<IReadOnlyList<BatchForGrading>>>, IUncachedQuery
{
    string IUncachedQuery.CacheBypassReason => "Batch readiness changes through intake jobs and gates grading, so reads stay live.";
}
