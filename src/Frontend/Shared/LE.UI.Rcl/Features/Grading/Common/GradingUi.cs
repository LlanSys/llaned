using System.Globalization;
using System.Text;
using MudBlazor;

namespace LE.UI.Rcl.Features.Grading.Common;

/// <summary>Display helpers shared by grading screens.</summary>
public static class GradingUi
{
    public static IReadOnlyList<string> RunStatuses { get; } = ["Queued", "Running", "Paused", "Completed", "CompletedWithReview", "Failed", "Cancelled"];

    public static Color StatusColor(string? status)
    {
        return status switch
        {
            "Completed" or "Graded" => Color.Success,
            "CompletedWithReview" or "NeedsReview" or "Paused" => Color.Warning,
            "Failed" => Color.Error,
            "Cancelled" => Color.Default,
            _ => Color.Info
        };
    }

    /// <summary>Splits a PascalCase value into words: CompletedWithReview becomes Completed With Review.</summary>
    public static string Label(string? value)
    {
        if (string.IsNullOrEmpty(value))
        {
            return string.Empty;
        }

        var text = new StringBuilder(value.Length + 8);

        for (var index = 0; index < value.Length; index++)
        {
            if (index > 0 && char.IsUpper(value[index]) && !char.IsUpper(value[index - 1]))
            {
                text.Append(' ');
            }

            text.Append(value[index]);
        }

        return text.ToString();
    }

    public static string Marks(decimal value)
    {
        return value.ToString("0.##", CultureInfo.InvariantCulture);
    }

    public static string Percent(decimal value)
    {
        return Math.Round(value * 100m, 0).ToString("0", CultureInfo.InvariantCulture) + "%";
    }

    public static string Money(decimal value)
    {
        return "$" + value.ToString("0.00##", CultureInfo.InvariantCulture);
    }

    public static string Tokens(long value)
    {
        return value.ToString("N0", CultureInfo.InvariantCulture);
    }
}
