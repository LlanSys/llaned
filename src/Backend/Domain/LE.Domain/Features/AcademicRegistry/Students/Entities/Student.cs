using System.Diagnostics.CodeAnalysis;
using LE.Domain.Features.AcademicRegistry.Common;
using LE.Domain.Shared.Contracts.Common;

namespace LE.Domain.Features.AcademicRegistry.Students.Entities;

/// <summary>A roster record. Students are not IAM accounts. Registration numbers are unique per workspace.</summary>
public class Student : ArchivableAcademicEntity
{
    public const int RegistrationNumberMaxLength = 40;
    public const int FullNameMaxLength = 200;
    public const int EmailMaxLength = 256;

    public string RegistrationNumber { get; private set; } = string.Empty;
    public string FullName { get; private set; } = string.Empty;
    public string? Email { get; private set; }
    public Guid? ProgrammeId { get; private set; }

    protected Student()
    {
    }

    [SetsRequiredMembers]
    private Student(string registrationNumber, string fullName, string? email, Guid? programmeId)
    {
        RegistrationNumber = registrationNumber;
        FullName = fullName;
        Email = email;
        ProgrammeId = programmeId;
        CreatedBy = ICurrentActorProvider.SystemActor;
    }

    public static Student Create(string registrationNumber, string fullName, string? email, Guid? programmeId)
    {
        return new Student(NormalizeRegistrationNumber(registrationNumber),
            AcademicCode.RequireText(fullName, "Full name", FullNameMaxLength), NormalizeEmail(email), programmeId);
    }

    public static string NormalizeRegistrationNumber(string? registrationNumber)
    {
        return AcademicCode.Require(registrationNumber, "Registration number", RegistrationNumberMaxLength);
    }

    /// <summary>Applies roster details. Returns true when anything changed.</summary>
    public bool UpdateDetails(string fullName, string? email, Guid? programmeId)
    {
        var name = AcademicCode.RequireText(fullName, "Full name", FullNameMaxLength);
        var normalizedEmail = NormalizeEmail(email);
        var changed = !string.Equals(FullName, name, StringComparison.Ordinal)
            || !string.Equals(Email, normalizedEmail, StringComparison.Ordinal)
            || ProgrammeId != programmeId;

        FullName = name;
        Email = normalizedEmail;
        ProgrammeId = programmeId;
        return changed;
    }

    private static string? NormalizeEmail(string? email)
    {
        var trimmed = email?.Trim();

        if (string.IsNullOrEmpty(trimmed))
        {
            return null;
        }

        if (trimmed.Length > EmailMaxLength || !IsPlausibleEmail(trimmed))
        {
            throw new AcademicRuleException("Enter a valid email address.");
        }

        return trimmed.ToLowerInvariant();
    }

    private static bool IsPlausibleEmail(string value)
    {
        var at = value.IndexOf('@', StringComparison.Ordinal);
        return at > 0 && at == value.LastIndexOf('@') && at < value.Length - 3
            && value.IndexOf('.', at) > at + 1 && !value.Any(char.IsWhiteSpace);
    }
}
