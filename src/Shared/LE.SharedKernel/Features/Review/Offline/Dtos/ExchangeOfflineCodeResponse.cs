namespace LE.SharedKernel.Features.Review.Offline.Dtos;

/// <summary>The device the copy now belongs to. DeviceToken is only returned when a new device was registered.</summary>
public sealed record ExchangeOfflineCodeResponse(Guid DeviceId, string? DeviceToken, Guid CheckoutId, Guid BatchReviewId, DateTimeOffset ExpiresAt);
