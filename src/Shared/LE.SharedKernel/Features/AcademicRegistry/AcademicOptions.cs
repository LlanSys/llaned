namespace LE.SharedKernel.Features.AcademicRegistry;

/// <summary>Wire values for registry choices. They match the Domain enum names.</summary>
public static class AcademicOptions
{
    public const int MaxPageSize = 200;

    public static IReadOnlyList<string> ProgrammeLevels { get; } = ["Certificate", "Diploma", "Degree", "Postgraduate"];
    public static IReadOnlyList<string> TermKinds { get; } = ["Semester", "Trimester", "Term"];
    public static IReadOnlyList<string> TermStatuses { get; } = ["Planned", "Active", "Closed"];
    public static IReadOnlyList<string> OfferingStatuses { get; } = ["Draft", "Active", "Closed"];
    public static IReadOnlyList<string> LecturerRoles { get; } = ["Lead", "Assistant", "Moderator"];
    public static IReadOnlyList<string> EnrollmentStatuses { get; } = ["Active", "Withdrawn"];

    public static bool IsOneOf(IReadOnlyList<string> options, string? value)
    {
        ArgumentNullException.ThrowIfNull(options);
        return value is not null && options.Contains(value, StringComparer.OrdinalIgnoreCase);
    }
}
