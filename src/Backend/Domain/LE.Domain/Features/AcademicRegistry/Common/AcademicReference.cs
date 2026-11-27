namespace LE.Domain.Features.AcademicRegistry.Common;

/// <summary>Guards for identifiers that point at other registry records or at IAM accounts.</summary>
public static class AcademicReference
{
    public const int UserIdMaxLength = 450;

    public static void RequireId(Guid id, string message)
    {
        if (id == Guid.Empty)
        {
            throw new AcademicRuleException(message);
        }
    }

    public static string RequireUserId(string? userId)
    {
        return OptionalUserId(userId) ?? throw new AcademicRuleException("Choose a user.");
    }

    public static string? OptionalUserId(string? userId)
    {
        var trimmed = userId?.Trim();

        if (string.IsNullOrEmpty(trimmed))
        {
            return null;
        }

        if (trimmed.Length > UserIdMaxLength)
        {
            throw new AcademicRuleException("The user reference is too long.");
        }

        return trimmed;
    }
}
