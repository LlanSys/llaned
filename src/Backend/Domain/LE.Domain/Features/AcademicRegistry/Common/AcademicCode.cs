using System.Text;

namespace LE.Domain.Features.AcademicRegistry.Common;

/// <summary>Normalises institution codes and registration numbers: trimmed, single-spaced and upper case.</summary>
public static class AcademicCode
{
    public const int MaxLength = 32;

    public static string Normalize(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return string.Empty;
        }

        var builder = new StringBuilder(value.Length);
        var pendingSpace = false;

        foreach (var character in value.Trim())
        {
            if (char.IsWhiteSpace(character))
            {
                pendingSpace = true;
                continue;
            }

            if (pendingSpace)
            {
                builder.Append(' ');
                pendingSpace = false;
            }

            builder.Append(char.ToUpperInvariant(character));
        }

        return builder.ToString();
    }

    public static string Require(string? value, string label, int maxLength = MaxLength)
    {
        var normalized = Normalize(value);

        if (normalized.Length == 0)
        {
            throw new AcademicRuleException($"{label} is required.");
        }

        if (normalized.Length > maxLength)
        {
            throw new AcademicRuleException($"{label} cannot exceed {maxLength} characters.");
        }

        return normalized;
    }

    public static string RequireText(string? value, string label, int maxLength)
    {
        var trimmed = value?.Trim() ?? string.Empty;

        if (trimmed.Length == 0)
        {
            throw new AcademicRuleException($"{label} is required.");
        }

        if (trimmed.Length > maxLength)
        {
            throw new AcademicRuleException($"{label} cannot exceed {maxLength} characters.");
        }

        return trimmed;
    }
}
