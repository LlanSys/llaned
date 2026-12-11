namespace LE.UI.Rcl.Features.Review.Offline.Services;

/// <summary>What a sync did, in words for the lecturer. Reached is false when the server could not be reached.</summary>
public sealed record OfflineSyncReport(bool Reached, string Message, int Applied, int Conflicts, int Refused, int Wiped)
{
    /// <summary>True when the lecturer should read the message: no connection, changes not accepted, or batches removed.</summary>
    public bool NeedsAttention => !Reached || Conflicts + Refused + Wiped > 0;
}
