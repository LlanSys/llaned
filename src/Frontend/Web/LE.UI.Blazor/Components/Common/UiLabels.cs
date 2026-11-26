using System.Globalization;

namespace LE.UI.Blazor.Components.Common;

public static class UiLabels
{
    public static string TitleCase(string? label)
    {
        return CultureInfo.InvariantCulture.TextInfo.ToTitleCase(label ?? string.Empty);
    }
}
