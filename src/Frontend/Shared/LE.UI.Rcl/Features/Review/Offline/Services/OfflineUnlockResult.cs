namespace LE.UI.Rcl.Features.Review.Offline.Services;

/// <summary>The outcome of entering the PIN. Wiped means that was the last wrong try and everything was deleted.</summary>
public sealed record OfflineUnlockResult(bool Unlocked, bool Wiped, int AttemptsLeft);
