namespace LE.UI.Rcl.Features.Review.Offline.Services;

/// <summary>A step in the offline app: done, or why not in words for the lecturer.</summary>
public sealed record OfflineOutcome(bool Succeeded, string? Error)
{
    public static OfflineOutcome Done { get; } = new(true, null);

    public static OfflineOutcome Failed(string error)
    {
        return new OfflineOutcome(false, error);
    }
}
