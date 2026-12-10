using LE.Application.Contracts.Interfaces.Common;
using LE.SharedKernel.Dtos.Common;
using LE.SharedKernel.Features.Review.Offline.Dtos;
using MediatR;

namespace LE.Application.Features.Review.Offline;

/// <summary>Applies a device's queued changes through the online review commands and says what to do with each copy.</summary>
public sealed record SyncOfflineCommand(OfflineDeviceActor Device, OfflineSyncRequest Request) : IRequest<AppResponse<OfflineSyncResponse>>, INoCacheInvalidation;
