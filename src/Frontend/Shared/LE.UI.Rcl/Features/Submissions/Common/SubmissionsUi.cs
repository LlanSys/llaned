using System.Globalization;
using MudBlazor;

namespace LE.UI.Rcl.Features.Submissions.Common;

/// <summary>Labels, colours and countdowns for the student screens.</summary>
public static class SubmissionsUi
{
    public const long MaxUploadBytes = 52_428_800;

    public static string Label(string? status)
    {
        return status switch
        {
            "NotSubmitted" => "Not Submitted",
            "Received" => "Received",
            "Checking" => "Checking",
            "Accepted" => "Accepted",
            "Problem" => "Needs Your Lecturer",
            "Excluded" => "Excluded",
            "Replaced" => "Replaced",
            "Upcoming" => "Not Open Yet",
            "Open" => "Open",
            "Late" => "Late Period",
            "Closed" => "Closed",
            null => string.Empty,
            _ => status
        };
    }

    public static Color Color(string? status)
    {
        return status switch
        {
            "Accepted" or "Open" => MudBlazor.Color.Success,
            "Received" or "Checking" or "Upcoming" => MudBlazor.Color.Info,
            "Problem" or "Late" or "NotSubmitted" => MudBlazor.Color.Warning,
            _ => MudBlazor.Color.Default
        };
    }

    /// <summary>"2 days 3 h", "3 h 10 min" or "12 min" until the instant; empty once it has passed.</summary>
    public static string Remaining(DateTimeOffset until, DateTimeOffset now)
    {
        var left = until - now;

        if (left <= TimeSpan.Zero)
        {
            return string.Empty;
        }

        if (left.TotalDays >= 1)
        {
            return string.Create(CultureInfo.InvariantCulture, $"{(int)left.TotalDays} days {left.Hours} h");
        }

        return left.TotalHours >= 1
            ? string.Create(CultureInfo.InvariantCulture, $"{(int)left.TotalHours} h {left.Minutes} min")
            : string.Create(CultureInfo.InvariantCulture, $"{Math.Max(1, (int)Math.Ceiling(left.TotalMinutes))} min");
    }

    public static string Marks(decimal value)
    {
        return value.ToString("0.##", System.Globalization.CultureInfo.InvariantCulture);
    }
}
