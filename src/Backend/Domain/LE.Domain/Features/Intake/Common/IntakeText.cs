namespace LE.Domain.Features.Intake.Common;

internal static class IntakeText
{
    public static string Required(string? value, string label, int maxLength)
    {
        var trimmed = value?.Trim() ?? string.Empty;

        if (trimmed.Length == 0)
        {
            throw new IntakeRuleException($"{label} is required.");
        }

        return Optional(trimmed, label, maxLength)!;
    }

    public static string? Optional(string? value, string label, int maxLength)
    {
        var trimmed = value?.Trim();

        if (string.IsNullOrEmpty(trimmed))
        {
            return null;
        }

        if (trimmed.Length > maxLength)
        {
            throw new IntakeRuleException($"{label} cannot exceed {maxLength} characters.");
        }

        return trimmed;
    }

    /// <summary>Keeps machine-read text within its column; extractors can return more than a person would write.</summary>
    public static string Clip(string? value, int maxLength)
    {
        var trimmed = value?.Trim() ?? string.Empty;
        return trimmed.Length <= maxLength ? trimmed : trimmed[..maxLength];
    }
}
