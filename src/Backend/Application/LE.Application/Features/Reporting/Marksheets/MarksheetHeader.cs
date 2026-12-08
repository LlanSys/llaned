namespace LE.Application.Features.Reporting.Marksheets;

/// <summary>The names printed on a marksheet.</summary>
public sealed record MarksheetHeader(
    string University,
    string FacultyName,
    string DepartmentName,
    string CourseCode,
    string CourseTitle,
    string TermName,
    string GroupCode);
