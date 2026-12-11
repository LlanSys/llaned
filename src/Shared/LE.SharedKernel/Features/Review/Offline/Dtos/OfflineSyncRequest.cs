namespace LE.SharedKernel.Features.Review.Offline.Dtos;

/// <summary>
/// Changes queued on the device, applied in order. CheckoutIds asks for the state of copies that have no changes;
/// WipedCheckoutIds confirms copies the device has deleted.
/// </summary>
public sealed class OfflineSyncRequest
{
    public IList<OfflineChangeRequest> Changes { get; init; } = [];

    public IList<Guid> CheckoutIds { get; init; } = [];

    public IList<Guid> WipedCheckoutIds { get; init; } = [];
}
