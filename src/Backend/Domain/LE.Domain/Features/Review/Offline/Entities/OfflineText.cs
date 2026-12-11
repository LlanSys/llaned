namespace LE.Domain.Features.Review.Offline.Entities;

internal static class OfflineText
{
    public const string DefaultLabel = "This browser";

    public static string Label(string? label)
    {
        var trimmed = label?.Trim();

        if (string.IsNullOrEmpty(trimmed))
        {
            return DefaultLabel;
        }

        return trimmed.Length <= OfflineDevice.LabelMaxLength ? trimmed : trimmed[..OfflineDevice.LabelMaxLength];
    }

    public static string? Clip(string? value, int maxLength)
    {
        var trimmed = value?.Trim();

        if (string.IsNullOrEmpty(trimmed))
        {
            return null;
        }

        return trimmed.Length <= maxLength ? trimmed : trimmed[..maxLength];
    }
}
