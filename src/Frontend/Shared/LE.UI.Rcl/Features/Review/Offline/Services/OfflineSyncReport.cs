namespace LE.UI.Rcl.Features.Review.Offline.Services;

/// <summary>What a sync did, in words for the lecturer. Reached is false when the server could not be reached.</summary>
public sealed record OfflineSyncReport(bool Reached, string Message, int Applied, int Conflicts, int Refused, int Wiped);
