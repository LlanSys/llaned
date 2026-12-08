using LE.Application.Contracts.Interfaces.Common;
using LE.SharedKernel.Dtos.Common;
using MediatR;

namespace LE.Application.Features.Intake.Review;

/// <summary>
/// Named Intake read for Review: the sitting behind each batch, so batches of the same exam can be told apart. It is a
/// system read with no row-level check; Review applies its own rules.
/// </summary>
public sealed record GetBatchSittingsQuery(IReadOnlyCollection<Guid> BatchIds) : IRequest<AppResponse<IReadOnlyList<BatchSitting>>>, IUncachedQuery
{
    string IUncachedQuery.CacheBypassReason => "Review lists are live and access-controlled, so the details they show stay live.";
}
