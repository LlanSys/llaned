namespace LE.UI.Rcl.Features.Review.Offline.Model;

/// <summary>A copy deleted from this device, kept until the server has been told (WipedCheckoutIds) with the copy's device token.</summary>
public sealed record OfflineWipe(Guid CheckoutId, Guid TenantId, string DeviceToken);
