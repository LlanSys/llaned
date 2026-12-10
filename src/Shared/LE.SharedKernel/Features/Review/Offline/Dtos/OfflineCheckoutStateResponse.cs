namespace LE.SharedKernel.Features.Review.Offline.Dtos;

/// <summary>
/// What a device should do with one offline copy. Status is Active, Expired, Returned or Revoked. When Wipe is true the
/// device deletes the copy; Reason says why.
/// </summary>
public sealed record OfflineCheckoutStateResponse(
    Guid CheckoutId,
    Guid BatchReviewId,
    string Status,
    DateTimeOffset ExpiresAt,
    DateTimeOffset? LastSyncAt,
    bool Wipe,
    string? Reason);
