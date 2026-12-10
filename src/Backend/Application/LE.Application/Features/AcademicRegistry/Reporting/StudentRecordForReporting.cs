namespace LE.Application.Features.AcademicRegistry.Reporting;

public sealed record StudentRecordForReporting(string RegistrationNumber, string FullName, string? ProgrammeName, IReadOnlyList<StudentCourseForReporting> Courses);
