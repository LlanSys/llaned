namespace LE.UI.Rcl.Features.Review.Offline.Model;

/// <summary>A batch a sync removed from this device, and the server's reason.</summary>
public sealed record OfflineRemoval(string Course, string? Reason);
