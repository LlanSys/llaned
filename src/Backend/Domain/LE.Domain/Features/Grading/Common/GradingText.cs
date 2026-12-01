namespace LE.Domain.Features.Grading.Common;

internal static class GradingText
{
    /// <summary>Keeps machine-produced text within its column; a model can return more than a column holds.</summary>
    public static string Clip(string? value, int maxLength)
    {
        var trimmed = value?.Trim() ?? string.Empty;
        return trimmed.Length <= maxLength ? trimmed : trimmed[..maxLength];
    }

    public static string? ClipOptional(string? value, int maxLength)
    {
        var clipped = Clip(value, maxLength);
        return clipped.Length == 0 ? null : clipped;
    }

    public static decimal Marks(decimal value)
    {
        return Math.Round(value, 2, MidpointRounding.AwayFromZero);
    }
}
