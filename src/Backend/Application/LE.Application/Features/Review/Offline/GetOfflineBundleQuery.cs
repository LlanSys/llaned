using LE.Application.Contracts.Interfaces.Common;
using LE.SharedKernel.Dtos.Common;
using LE.SharedKernel.Features.Review.Offline.Dtos;
using MediatR;

namespace LE.Application.Features.Review.Offline;

/// <summary>The batch for offline use. Rechecks access first, so it may revoke the copy and records the download.</summary>
public sealed record GetOfflineBundleQuery(OfflineDeviceActor Device, Guid CheckoutId) : IRequest<AppResponse<OfflineBundleResponse>>, IUncachedQuery
{
    string IUncachedQuery.CacheBypassReason => "Offline copies are rechecked against live access on every call.";
}
