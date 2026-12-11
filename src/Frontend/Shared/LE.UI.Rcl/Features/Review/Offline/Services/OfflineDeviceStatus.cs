namespace LE.UI.Rcl.Features.Review.Offline.Services;

/// <summary>Whether this browser has an offline PIN, whether the store is open, and wrong PINs so far.</summary>
public sealed record OfflineDeviceStatus(bool HasPin, bool Unlocked, int FailedAttempts, int MaxAttempts);
