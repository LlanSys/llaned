namespace LE.Domain.Features.Assessment.Common;

internal static class AssessmentText
{
    public static string Required(string? value, string label, int maxLength)
    {
        var trimmed = value?.Trim() ?? string.Empty;

        if (trimmed.Length == 0)
        {
            throw new AssessmentRuleException($"{label} is required.");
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
            throw new AssessmentRuleException($"{label} cannot exceed {maxLength} characters.");
        }

        return trimmed;
    }

    public static void Marks(decimal marks, string label)
    {
        if (marks <= 0 || marks > 1000 || decimal.Round(marks, 2) != marks)
        {
            throw new AssessmentRuleException($"{label} must be between 0.01 and 1000 with at most two decimals.");
        }
    }
}
