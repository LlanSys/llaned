namespace LE.Application.Features.AcademicRegistry.Reporting;

public sealed record OfferingForReporting(string FacultyName, string DepartmentName, IReadOnlyList<StudentForReporting> Students);
