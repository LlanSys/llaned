using LE.Application.Contracts.Interfaces.Common;
using LE.SharedKernel.Dtos.Common;
using MediatR;

namespace LE.Application.Features.Review.Offline;

/// <summary>The device a device token belongs to in the current workspace; NotFound when there is none.</summary>
public sealed record FindOfflineDeviceQuery(string Token) : IRequest<AppResponse<OfflineDeviceIdentity>>, IUncachedQuery
{
    string IUncachedQuery.CacheBypassReason => "Device tokens are credentials; every call is checked against the store.";
}
