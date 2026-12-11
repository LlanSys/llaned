using MudBlazor;

namespace LE.UI.Rcl.Features.Review.Offline;

/// <summary>Display helpers for offline copies, online and in the offline app.</summary>
public static class OfflineUi
{
    /// <summary>A copy's state on the device, in the lecturer's words.</summary>
    public static string StateLabel(string? state)
    {
        return state switch
        {
            "Active" => "Active",
            "Expired" => "Expired: locked, sync only",
            "Revoked" => "Revoked: wiping",
            _ => state ?? string.Empty
        };
    }

    public static string Changes(int count)
    {
        return count == 1 ? "1 change" : $"{count} changes";
    }

    public static Color StatusColor(string? status)
    {
        return status switch
        {
            "Active" => Color.Success,
            "Expired" => Color.Warning,
            "Revoked" => Color.Error,
            _ => Color.Default
        };
    }
}
