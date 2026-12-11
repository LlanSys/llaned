namespace LE.UI.Rcl.Features.Review.Offline.Services;

/// <summary>How far a download has got.</summary>
public sealed record OfflineDownloadProgress(string Step, int Done, int Total);
