namespace LE.SharedKernel.Features.Review.Offline.Dtos;

/// <summary>
/// The device the copy now belongs to. DeviceToken is only returned when a new device was registered. WipeKey is only
/// returned when the device gets its wipe report key, which the browser keeps outside its encrypted store.
/// </summary>
public sealed record ExchangeOfflineCodeResponse(Guid DeviceId, string? DeviceToken, Guid CheckoutId, Guid BatchReviewId, DateTimeOffset ExpiresAt,
    string? WipeKey = null);
