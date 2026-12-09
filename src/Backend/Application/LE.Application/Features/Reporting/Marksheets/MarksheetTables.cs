using System.Globalization;
using System.Text;
using LE.Application.Features.Reporting.Contracts;

namespace LE.Application.Features.Reporting.Marksheets;

/// <summary>A marksheet as a workbook for checking marks, and as a CSV file for the university system.</summary>
public static class MarksheetTables
{
    private static readonly string[] CsvColumns =
        ["RegistrationNumber", "FullName", "CourseCode", "Term", "Group", "Cat", "Exam", "Total", "Grade", "Status"];

    public static SpreadsheetDocument Workbook(MarksheetDocument document)
    {
        ArgumentNullException.ThrowIfNull(document);
        var header = document.Content.Header;
        var results = document.Content.Results;

        var marks = new SpreadsheetSheet("Marks",
            [
                new("Registration Number", 24), new("Name", 32), new($"CAT ({results.CatPercent})", 12), new($"Exam ({100 - results.CatPercent})", 12),
                new("Supplementary %", 18), new("Total", 10), new("Grade", 14), new("Status", 12), new("Note", 36)
            ],
            results.Rows.Select(IReadOnlyList<object?> (row) =>
                [row.RegistrationNumber, row.FullName, row.Cat, row.Exam, row.Supplementary, row.Total, row.Grade, row.Status, row.Note]).ToList());

        var details = new List<IReadOnlyList<object?>>
        {
            new object?[] { "Status", document.Version is { } version ? $"Version {version}, issued {document.IssuedOn}" : "DRAFT" },
            new object?[] { "University", header.University },
            new object?[] { "Faculty", header.FacultyName },
            new object?[] { "Department", header.DepartmentName },
            new object?[] { "Course", $"{header.CourseCode} {header.CourseTitle}" },
            new object?[] { "Term", header.TermName },
            new object?[] { "Group", header.GroupCode },
            new object?[] { "Exams counted", string.Join(", ", results.Exams.Select(exam => exam.Title)) }
        };

        details.AddRange(results.Scales.Select(IReadOnlyList<object?> (scale) => [$"Grades: {scale.Name}", Describe(scale)]));
        return new SpreadsheetDocument([marks, new SpreadsheetSheet("Details", [new("Item", 24), new("Value", 80)], details)]);
    }

    public static byte[] Csv(MarksheetDocument document)
    {
        ArgumentNullException.ThrowIfNull(document);
        var header = document.Content.Header;
        var builder = new StringBuilder();
        Line(builder, CsvColumns);

        foreach (var row in document.Content.Results.Rows)
        {
            Line(builder, [row.RegistrationNumber, row.FullName, header.CourseCode, header.TermName, header.GroupCode, Number(row.Cat), Number(row.Exam),
                Number(row.Total), row.Grade, row.Status]);
        }

        return new UTF8Encoding(encoderShouldEmitUTF8Identifier: false).GetBytes(builder.ToString());
    }

    /// <summary>A scale in one line, such as "A 70-100, B 60-69, pass mark 40".</summary>
    public static string Describe(MarksheetScale scale)
    {
        ArgumentNullException.ThrowIfNull(scale);
        var bands = scale.Bands.Select((band, index) => $"{band.Grade} {band.MinMark}-{(index == 0 ? 100 : scale.Bands[index - 1].MinMark - 1)}");
        return $"{string.Join(", ", bands)}; pass mark {scale.PassMark}";
    }

    public static IReadOnlyList<string> Signatories { get; } = ["Examiner", "Department Chair", "External Examiner"];

    public static string Mark(decimal? value)
    {
        return value is null ? "-" : Number(value);
    }

    public static string Footer(MarksheetDocument document)
    {
        ArgumentNullException.ThrowIfNull(document);
        return document.Version is { } version ? $"Version {version} · Issued {document.IssuedOn}" : "Draft: not for official use";
    }

    /// <summary>Students per grade, the exams counted and the scales used, a line each.</summary>
    public static IReadOnlyList<string> Summary(MarksheetResults results)
    {
        ArgumentNullException.ThrowIfNull(results);
        var grades = results.Rows.Where(row => row.Grade is not null).GroupBy(row => row.Grade!).ToDictionary(group => group.Key, group => group.Count());

        // Highest grade first, following the scales the students were graded on.
        var order = results.Scales.SelectMany(scale => scale.Bands).OrderByDescending(band => band.MinMark).Select(band => band.Grade).Distinct();
        var counts = order.Where(grades.ContainsKey).Select(grade => $"{grade}: {grades[grade]}").ToList();
        var ungraded = results.Rows.Count(row => row.Grade is null);

        if (ungraded > 0)
        {
            counts.Add($"No grade: {ungraded}");
        }

        return
        [
            $"Students: {results.Rows.Count}   {string.Join("   ", counts)}",
            $"Exams counted: {string.Join(", ", results.Exams.Select(exam => exam.Title))}",
            .. results.Scales.Select(scale => $"Grades ({scale.Name}): {Describe(scale)}")
        ];
    }

    private static string Number(decimal? value)
    {
        return value?.ToString("0.##", CultureInfo.InvariantCulture) ?? string.Empty;
    }

    private static void Line(StringBuilder builder, IReadOnlyList<string?> values)
    {
        builder.AppendJoin(',', values.Select(Field)).Append("\r\n");
    }

    /// <summary>Quotes a value where needed, and stops a name that starts like a formula from running when the file is opened in Excel.</summary>
    private static string Field(string? value)
    {
        var text = value ?? string.Empty;

        if (text.TrimStart() is ['=' or '+' or '-' or '@', ..] || text is ['\t' or '\r' or '\n', ..])
        {
            text = "'" + text;
        }

        return text.AsSpan().IndexOfAny("\",\r\n") >= 0 ? $"\"{text.Replace("\"", "\"\"", StringComparison.Ordinal)}\"" : text;
    }
}
