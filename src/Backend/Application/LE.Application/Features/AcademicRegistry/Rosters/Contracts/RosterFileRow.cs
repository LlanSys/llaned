namespace LE.Application.Features.AcademicRegistry.Rosters.Contracts;

/// <summary>One data row. <see cref="Error"/> is set when the row's shape is wrong or it repeats an earlier row.</summary>
public sealed record RosterFileRow(
    int LineNumber,
    string RegistrationNumber,
    string FullName,
    string? Email,
    string? ProgrammeCode,
    string? Error = null);
