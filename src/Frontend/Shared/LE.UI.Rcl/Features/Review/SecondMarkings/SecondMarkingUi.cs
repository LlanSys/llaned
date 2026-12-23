using MudBlazor;

namespace LE.UI.Rcl.Features.Review.SecondMarkings;

/// <summary>Display helpers for second marking.</summary>
public static class SecondMarkingUi
{
    public static string Status(string status)
    {
        return status switch
        {
            "Open" => "To Mark",
            "Differs" => "Marks Differ",
            "WithThirdMarker" => "With Third Marker",
            _ => status
        };
    }

    public static Color StatusColor(string status)
    {
        return status switch
        {
            "Settled" => Color.Success,
            "Differs" or "WithThirdMarker" => Color.Warning,
            _ => Color.Info
        };
    }

    public static string Outcome(string outcome)
    {
        return outcome switch
        {
            "Averaged" => "Average of both marks",
            "Agreed" => "Agreed by the markers",
            "ThirdMarker" => "Decided by the third marker",
            _ => string.Empty
        };
    }

    public static string Scope(string scope)
    {
        return scope switch
        {
            "All" => "Every script",
            "Sample" => "A sample (10%, at least 5)",
            _ => "Off"
        };
    }

    public static string Marks(decimal? value)
    {
        return value is { } mark ? Common.ReviewUi.Marks(mark) : "–";
    }
}
