namespace LE.UI.Rcl.Features.Review.Common;

/// <summary>
/// Where the review screens live: online under /review, or in the offline marking app under /marking. Offline, the
/// screens keep to the steps a lecturer may take on a device: save a mark, comment and approve a script.
/// </summary>
public sealed class ReviewLinks
{
    private ReviewLinks(string home, bool isOffline)
    {
        Home = home;
        IsOffline = isOffline;
    }

    public static ReviewLinks Online { get; } = new("/review", isOffline: false);

    public static ReviewLinks Offline { get; } = new("/marking", isOffline: true);

    public string Home
    {
        get;
    }

    public bool IsOffline
    {
        get;
    }

    public string HomeLabel => IsOffline ? "Back To Offline Batches" : "Back To Review";

    public string Batch(Guid id)
    {
        return $"{Home}/batches/{id}";
    }

    public string Script(Guid id)
    {
        return $"{Home}/scripts/{id}";
    }

    /// <summary>Second marking is online only, so its link is the same everywhere.</summary>
    public static string SecondMarking(Guid id)
    {
        return $"/review/scripts/{id}/second-marking";
    }

    public string Script(Guid id, Guid answerId)
    {
        return $"{Home}/scripts/{id}?answer={answerId}";
    }
}
