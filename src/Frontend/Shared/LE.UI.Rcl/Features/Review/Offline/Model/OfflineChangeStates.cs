namespace LE.UI.Rcl.Features.Review.Offline.Model;

/// <summary>Where a change made offline stands.</summary>
public static class OfflineChangeStates
{
    /// <summary>Waiting to be sent.</summary>
    public const string Pending = "Pending";

    /// <summary>Someone else changed the script since; the lecturer keeps theirs or takes the server's.</summary>
    public const string Conflict = "Conflict";

    /// <summary>The server refused it, for example because the batch was submitted. The lecturer dismisses it.</summary>
    public const string Refused = "Refused";
}
