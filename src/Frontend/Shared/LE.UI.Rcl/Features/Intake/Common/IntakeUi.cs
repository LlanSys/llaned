using System.Globalization;
using MudBlazor;

namespace LE.UI.Rcl.Features.Intake.Common;

/// <summary>Display helpers shared by intake screens.</summary>
public static class IntakeUi
{
    public const long MaxUploadBytes = 52_428_800;

    public static Color StatusColor(string? status)
    {
        return status switch
        {
            "Ready" or "ReadyForGrading" or "Resolved" => Color.Success,
            "Exception" or "NeedsAttention" or "Open" => Color.Warning,
            "Excluded" or "Dismissed" or "Superseded" or "Closed" => Color.Default,
            "Failed" => Color.Error,
            _ => Color.Info
        };
    }

    public static string Confidence(decimal value)
    {
        return Math.Round(value * 100m, 0).ToString("0", CultureInfo.InvariantCulture) + "%";
    }
}
