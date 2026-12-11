using LE.Application.Contracts.Interfaces.Common;
using LE.Application.Features.Review.Common;
using LE.SharedKernel.Dtos.Common;
using LE.SharedKernel.Features.Review.Offline.Dtos;
using MediatR;

namespace LE.Application.Features.Review.Offline;

/// <summary>
/// Offline copies, newest first: the user's own, or everyone's for review.manage-all. BatchId (review or intake batch id)
/// narrows to one batch; Current leaves out copies that have ended.
/// </summary>
public sealed record GetOfflineCheckoutsQuery(ReviewActor Actor, Guid? BatchId, bool Current)
    : IRequest<AppResponse<IReadOnlyList<OfflineCheckoutResponse>>>, IUncachedQuery
{
    string IUncachedQuery.CacheBypassReason => "Devices change these copies as they sync.";
}
