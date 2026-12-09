namespace LE.Application.Features.AcademicRegistry.Reporting;

/// <summary>Active enrolments only: a student who moved group counts in the new one.</summary>
public sealed record ProgrammeTermForReporting(
    string FacultyName,
    string DepartmentName,
    string ProgrammeCode,
    string ProgrammeName,
    string TermName,
    IReadOnlyList<StudentForReporting> Students,
    IReadOnlyList<TermOfferingForReporting> Offerings,
    IReadOnlyList<EnrollmentForReporting> Enrollments);
