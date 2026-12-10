namespace LE.UI.Rcl.Features.Review.Offline.Model;

/// <summary>What one sync did to one copy: changes accepted, in conflict and refused, and whether to wipe the copy.</summary>
public sealed record OfflineSyncResult(int Applied, int Conflicts, int Refused, bool Wipe, IReadOnlyCollection<Guid> ChangedScripts);
