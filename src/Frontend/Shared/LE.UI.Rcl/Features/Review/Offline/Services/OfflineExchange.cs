namespace LE.UI.Rcl.Features.Review.Offline.Services;

/// <summary>A one-time code exchanged for this device: the copy it gave and the device token to reach it with.</summary>
public sealed record OfflineExchange(Guid CheckoutId, Guid BatchReviewId, Guid TenantId, Guid DeviceId, string DeviceToken, DateTimeOffset ExpiresAt);
