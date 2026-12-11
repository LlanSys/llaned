namespace LE.UI.Rcl.Features.Review.Offline.Services;

/// <summary>The browser's storage: bytes used, the quota, and whether it promised to keep the data.</summary>
public sealed record OfflineStorageInfo(long Usage, long Quota, bool Persisted);
