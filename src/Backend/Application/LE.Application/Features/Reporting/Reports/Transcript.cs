using LE.Application.Features.AcademicRegistry.Reporting;
using LE.Application.Features.Reporting.Contracts;
using LE.Application.Features.Reporting.Marksheets;

namespace LE.Application.Features.Reporting.Reports;

/// <summary>One student's results from issued marksheets, a table per term.</summary>
public static class Transcript
{
    private static readonly string[] Signatories = ["Registrar"];

    /// <summary>The transcript, or null when the student has no issued results.</summary>
    public static ReportDocument? Document(StudentRecordForReporting student, IReadOnlyList<IssuedResults> issued, bool gradesOnly, string university, string printedOn)
    {
        ArgumentNullException.ThrowIfNull(student);
        ArgumentNullException.ThrowIfNull(issued);

        var courses = student.Courses.ToDictionary(course => course.OfferingId);

        // A course the student left counts only if they got a result first.
        var results = issued
            .Where(item => courses.ContainsKey(item.OfferingId))
            .SelectMany(item => item.Content.Results.Rows
                .Where(row => string.Equals(row.RegistrationNumber, student.RegistrationNumber, StringComparison.Ordinal))
                .Where(row => row.Total is not null || courses[item.OfferingId].IsActive)
                .Select(row => (item.Content.Header, Row: row, StartsOn: courses[item.OfferingId].TermStartsOn ?? DateOnly.FromDateTime(item.IssuedAt.UtcDateTime))))
            .ToList();

        if (results.Count == 0)
        {
            return null;
        }

        var tables = results
            .GroupBy(result => result.Header.TermName, StringComparer.Ordinal)
            .OrderBy(term => term.Min(result => result.StartsOn))
            .Select(term => Table(term.Key, term.OrderBy(result => result.Header.CourseCode, StringComparer.OrdinalIgnoreCase).Select(result => (result.Header, result.Row)), gradesOnly))
            .ToList();

        List<string> lines = [$"Name: {student.FullName}", $"Registration No.: {student.RegistrationNumber}"];

        if (student.ProgrammeName is { } programme)
        {
            lines.Add($"Programme: {programme}");
        }

        return new ReportDocument(university, "TRANSCRIPT", lines, Landscape: false, tables, [], Signatories, $"Issued results as at {printedOn}");
    }

    private static ReportTable Table(string term, IEnumerable<(MarksheetHeader Header, MarksheetRow Row)> results, bool gradesOnly)
    {
        List<ReportColumn> columns = [new("Course", 3), new("Title", 8), new("Grade", 3), new("Result", 3)];

        if (!gradesOnly)
        {
            columns.Insert(2, new ReportColumn("Mark", 2));
        }

        var rows = results.Select(IReadOnlyList<string> (result) =>
        {
            List<string> cells = [result.Header.CourseCode, result.Header.CourseTitle, result.Row.Grade ?? "-", result.Row.Status];

            if (!gradesOnly)
            {
                cells.Insert(2, MarksheetTables.Mark(result.Row.Total));
            }

            return cells;
        }).ToList();

        return new ReportTable(term, columns, rows);
    }
}
