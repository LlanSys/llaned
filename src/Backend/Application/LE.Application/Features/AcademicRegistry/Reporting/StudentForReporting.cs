namespace LE.Application.Features.AcademicRegistry.Reporting;

/// <summary>An actively enrolled student with the programme that decides their grade scale, if one is recorded.</summary>
public sealed record StudentForReporting(Guid StudentId, string RegistrationNumber, string FullName, Guid? ProgrammeId, string? ProgrammeName, string? ProgrammeLevel);
