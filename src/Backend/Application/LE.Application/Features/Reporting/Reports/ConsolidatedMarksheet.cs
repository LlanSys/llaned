using System.Globalization;
using LE.Application.Features.AcademicRegistry.Reporting;
using LE.Application.Features.Reporting.Contracts;
using LE.Application.Features.Reporting.Marksheets;
using LE.Domain.Features.Reporting.Results;

namespace LE.Application.Features.Reporting.Reports;

/// <summary>
/// One programme and term: a row per student, a column per course. Marks come only from issued marksheets, matched by
/// registration number, which never changes.
/// </summary>
public sealed class ConsolidatedMarksheet
{
    /// <summary>More courses than this go into another table, so the print stays readable.</summary>
    private const int CoursesPerTable = 8;

    private const string NotIssued = "Not issued";
    private static readonly string[] Signatories = ["Department Chair", "Dean"];

    private readonly ProgrammeTermForReporting _term;
    private readonly List<Course> _courses;
    private readonly List<Line> _lines;

    public ConsolidatedMarksheet(ProgrammeTermForReporting term, IReadOnlyList<IssuedResults> issued)
    {
        ArgumentNullException.ThrowIfNull(term);
        ArgumentNullException.ThrowIfNull(issued);
        _term = term;

        var offerings = term.Offerings.ToDictionary(offering => offering.OfferingId);
        var rows = issued.ToDictionary(item => item.OfferingId, item => item.Content.Results.Rows.ToLookup(row => row.RegistrationNumber, StringComparer.Ordinal));
        var enrollments = term.Enrollments.Where(item => offerings.ContainsKey(item.OfferingId)).ToLookup(item => item.StudentId, item => item.OfferingId);

        _courses = term.Enrollments.Select(item => offerings.GetValueOrDefault(item.OfferingId)).OfType<TermOfferingForReporting>()
            .GroupBy(offering => offering.CourseId)
            .Select(group => new Course(group.Key, group.First().CourseCode, group.First().CourseTitle))
            .OrderBy(course => course.Code, StringComparer.OrdinalIgnoreCase)
            .ToList();

        _lines = term.Students.Where(student => enrollments.Contains(student.StudentId))
            .OrderBy(student => student.RegistrationNumber, StringComparer.OrdinalIgnoreCase)
            .Select(student => new Line(student, enrollments[student.StudentId]
                .GroupBy(id => offerings[id].CourseId)
                .ToDictionary(group => group.Key, group => Cell(group, student.RegistrationNumber, rows))))
            .ToList();
    }

    /// <summary>Whether any student here is on an issued marksheet.</summary>
    public bool HasResults => _lines.Exists(line => line.Cells.Values.Any(cell => cell.Status != NotIssued));

    public ReportDocument Document(string university, string printedOn)
    {
        var tables = _courses.Chunk(CoursesPerTable).Select(Table).ToList();
        var lines = new[] { $"{_term.FacultyName} · {_term.DepartmentName}".Trim(' ', '·'), $"{_term.ProgrammeCode} · {_term.ProgrammeName}", _term.TermName };
        return new ReportDocument(university, "CONSOLIDATED MARKSHEET", lines.Where(line => line.Length > 0).ToList(), Landscape: true, tables, Notes(), Signatories,
            $"Issued results as at {printedOn}");
    }

    public SpreadsheetDocument Workbook(string university, string printedOn)
    {
        List<SpreadsheetColumn> columns = [new("Registration Number", 24), new("Name", 32)];

        foreach (var course in _courses)
        {
            columns.Add(new SpreadsheetColumn($"{course.Code} Mark", 16));
            columns.Add(new SpreadsheetColumn($"{course.Code} Grade", 16));
        }

        columns.Add(new SpreadsheetColumn("Courses", 10));
        columns.Add(new SpreadsheetColumn("Passed", 10));

        var results = _lines.Select(IReadOnlyList<object?> (line) =>
        {
            List<object?> cells = [line.Student.RegistrationNumber, line.Student.FullName];

            foreach (var course in _courses)
            {
                var cell = line.Cells.GetValueOrDefault(course.Id);
                cells.Add(cell?.Row?.Total);
                cells.Add(cell is null ? null : cell.Row?.Grade ?? cell.Status);
            }

            cells.Add(line.Cells.Count);
            cells.Add(line.Passed);
            return cells;
        }).ToList();

        List<IReadOnlyList<object?>> details =
        [
            new object?[] { "University", university },
            new object?[] { "Programme", $"{_term.ProgrammeCode} {_term.ProgrammeName}" },
            new object?[] { "Term", _term.TermName },
            new object?[] { "Issued results as at", printedOn },
            .. _courses.Select(IReadOnlyList<object?> (course) => [course.Code, course.Title])
        ];

        return new SpreadsheetDocument([new SpreadsheetSheet("Results", columns, results), new SpreadsheetSheet("Details", [new("Item", 24), new("Value", 60)], details)]);
    }

    private ReportTable Table(Course[] courses)
    {
        List<ReportColumn> columns = [new("No.", 2), new("Registration No.", 6), new("Name", 8), .. courses.Select(course => new ReportColumn(course.Code, 4))];
        var isLast = courses[^1] == _courses[^1];

        if (isLast)
        {
            columns.Add(new ReportColumn("Passed", 3));
        }

        var rows = _lines.Select(IReadOnlyList<string> (line, index) =>
        {
            List<string> cells = [(index + 1).ToString(CultureInfo.InvariantCulture), line.Student.RegistrationNumber, line.Student.FullName];
            cells.AddRange(courses.Select(course => line.Cells.GetValueOrDefault(course.Id) is { } cell ? Text(cell) : "-"));

            if (isLast)
            {
                cells.Add(string.Create(CultureInfo.InvariantCulture, $"{line.Passed} of {line.Cells.Count}"));
            }

            return cells;
        }).ToList();

        return new ReportTable(null, columns, rows);
    }

    private List<string> Notes()
    {
        List<string> notes = [.. _courses.Select(course => $"{course.Code}: {course.Title}")];

        if (_lines.Exists(line => line.Cells.Values.Any(cell => cell.Status == NotIssued)))
        {
            notes.Add("Not issued: the result is not on an issued marksheet yet.");
        }

        return notes;
    }

    /// <summary>A student active in two groups of a course, with a result in each, has no single result.</summary>
    private static CourseCell Cell(IEnumerable<Guid> offeringIds, string registrationNumber, Dictionary<Guid, ILookup<string, MarksheetRow>> issued)
    {
        var rows = offeringIds.SelectMany(id => issued.TryGetValue(id, out var sheet) ? sheet[registrationNumber] : []).ToList();
        var results = rows.FindAll(row => row.Total is not null);

        if (results.Count > 1)
        {
            return new CourseCell(null, nameof(ResultStatus.Unclear));
        }

        var row = results.Count == 1 ? results[0] : rows.FirstOrDefault();
        return new CourseCell(row, row?.Status ?? NotIssued);
    }

    private static string Text(CourseCell cell)
    {
        return cell.Row is { Total: { } total } row ? string.Create(CultureInfo.InvariantCulture, $"{total} {row.Grade}") : cell.Status;
    }

    private sealed record Course(Guid Id, string Code, string Title);

    private sealed record CourseCell(MarksheetRow? Row, string Status);

    private sealed record Line(StudentForReporting Student, Dictionary<Guid, CourseCell> Cells)
    {
        public int Passed => Cells.Values.Count(cell => cell.Status == nameof(ResultStatus.Pass));
    }
}
