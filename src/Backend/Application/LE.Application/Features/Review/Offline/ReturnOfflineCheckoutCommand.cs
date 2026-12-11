using LE.Application.Contracts.Interfaces.Common;
using LE.SharedKernel.Dtos.Common;
using LE.SharedKernel.Features.Review.Offline.Dtos;
using MediatR;

namespace LE.Application.Features.Review.Offline;

/// <summary>The device is finished with a copy (after its last sync) and removes it.</summary>
public sealed record ReturnOfflineCheckoutCommand(OfflineDeviceActor Device, Guid CheckoutId)
    : IRequest<AppResponse<OfflineCheckoutStateResponse>>, INoCacheInvalidation;
