using FluentValidation;

namespace LE.SharedKernel.Validation.Features.AcademicRegistry.Common;

/// <summary>Field rules shared by registry request validators. Codes are normalised server-side.</summary>
public static class AcademicRules
{
    public const int CodeMaxLength = 32;

    public static IRuleBuilderOptions<T, string> AcademicCode<T>(this IRuleBuilder<T, string> rule, string label)
    {
        return rule
            .Must(value => !string.IsNullOrWhiteSpace(value)).WithMessage($"{label} is required.")
            .Must(value => value is null || value.Trim().Length <= CodeMaxLength)
            .WithMessage($"{label} cannot exceed {CodeMaxLength} characters.")
            .Must(value => value is null || value.All(character => char.IsLetterOrDigit(character)
                || character is ' ' or '-' or '/' or '.' or '_'))
            .WithMessage($"{label} may contain letters, numbers, spaces, hyphens, slashes, dots and underscores.");
    }

    public static IRuleBuilderOptions<T, string> RequiredText<T>(this IRuleBuilder<T, string> rule, string label, int maxLength)
    {
        return rule
            .Must(value => !string.IsNullOrWhiteSpace(value)).WithMessage($"{label} is required.")
            .Must(value => value is null || value.Trim().Length <= maxLength)
            .WithMessage($"{label} cannot exceed {maxLength} characters.");
    }
}
