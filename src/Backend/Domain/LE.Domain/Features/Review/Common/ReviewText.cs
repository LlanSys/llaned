namespace LE.Domain.Features.Review.Common;

internal static class ReviewText
{
    public static decimal Marks(decimal value)
    {
        return Math.Round(value, 2, MidpointRounding.AwayFromZero);
    }

    public static string? Optional(string? value, int maxLength, string name)
    {
        var trimmed = value?.Trim();

        if (string.IsNullOrEmpty(trimmed))
        {
            return null;
        }

        return trimmed.Length <= maxLength ? trimmed : throw new ReviewRuleException($"{name} must be {maxLength} characters or fewer.");
    }

    public static string Required(string? value, int maxLength, string name, string missingMessage)
    {
        return Optional(value, maxLength, name) ?? throw new ReviewRuleException(missingMessage);
    }
}
