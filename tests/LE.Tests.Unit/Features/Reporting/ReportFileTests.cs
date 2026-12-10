using System.IO.Compression;
using System.Text;
using LE.Application.Features.AcademicRegistry.Reporting;
using LE.Application.Features.Reporting.Contracts;
using LE.Application.Features.Reporting.Marksheets;
using LE.Application.Features.Reporting.Reports;
using LE.Domain.Features.Reporting.Results;
using LE.Infrastructure.Features.Documents;
using LE.Infrastructure.Features.Reporting;
using LE.Tests.Unit.Features.Documents;

namespace LE.Tests.Unit.Features.Reporting;

public sealed class ReportFileTests
{
    private static readonly Guid Algorithms = Guid.CreateVersion7();
    private static readonly Guid AlgorithmsB = Guid.CreateVersion7();
    private static readonly Guid Networks = Guid.CreateVersion7();
    private static readonly StudentForReporting Amina = Student("CSC/1", "Amina");
    private static readonly StudentForReporting Brian = Student("CSC/2", "Brian");

    [Fact]
    public void DistributionCountsOnlyStudentsWithAResult()
    {
        var distribution = GradeDistribution.Of(Results(Row("1", 70, "A"), Row("2", 45, "D"), Row("3", 30, "E"), Row("4", null, null)));
        Assert.Equal([("A", 1), ("B", 0), ("C", 0), ("D", 1), ("E", 1)], distribution.Grades.Select(item => (item.Grade, item.Students)));
        Assert.Equal((3, 1, 48.3m, 66.7m), (distribution.WithResult, distribution.WithoutResult, distribution.Mean, distribution.PassRate));

        var empty = GradeDistribution.Of(Results(Row("4", null, null)));
        Assert.Equal((0, 1, null, null), (empty.WithResult, empty.WithoutResult, empty.Mean, empty.PassRate));
    }

    [Fact]
    public void ConsolidatedMarksheetNeverGuessesAResult()
    {
        var sheet = Consolidated([(Algorithms, Amina), (Algorithms, Brian), (Networks, Amina)], Issued(Algorithms, Row("CSC/1", 65, "B"), Row("CSC/2", null, null)));
        Assert.True(sheet.HasResults);
        var table = Assert.Single(sheet.Document("University", "09 Dec 2026").Tables);
        Assert.Equal(["No.", "Registration No.", "Name", "CSC 301", "CSC 302", "Passed"], table.Columns.Select(column => column.Heading));
        Assert.Equal(["1", "CSC/1", "Amina", "65 B", "Not issued", "1 of 2"], table.Rows[0]);
        Assert.Equal(["2", "CSC/2", "Brian", "Missing", "-", "0 of 1"], table.Rows[1]);

        var workbook = sheet.Workbook("University", "09 Dec 2026");
        Assert.Equal(["CSC/1", "Amina", 65, "B", null, "Not issued", 2, 1], workbook.Sheets[0].Rows[0]);
        Assert.Equal(["CSC/2", "Brian", null, "Missing", null, null, 1, 0], workbook.Sheets[0].Rows[1]);

        Assert.False(Consolidated([(Networks, Amina)], Issued(Algorithms, Row("CSC/1", 65, "B"))).HasResults);
    }

    [Fact]
    public void TwoResultsForOneCourseAreUnclear()
    {
        (Guid, StudentForReporting)[] both = [(Algorithms, Amina), (AlgorithmsB, Amina)];
        var unclear = Consolidated(both, Issued(Algorithms, Row("CSC/1", 65, "B")), Issued(AlgorithmsB, Row("CSC/1", 30, "E")));
        Assert.Equal("Unclear", unclear.Document("University", "today").Tables[0].Rows[0][3]);

        var moved = Consolidated(both, Issued(Algorithms, Row("CSC/1", 65, "B")), Issued(AlgorithmsB, Row("CSC/1", null, null)));
        Assert.Equal("65 B", moved.Document("University", "today").Tables[0].Rows[0][3]);
    }

    [Fact]
    public void ManyCoursesSpreadOverTables()
    {
        var courses = Enumerable.Range(1, 9).Select(number => new TermOfferingForReporting(Guid.CreateVersion7(), Guid.CreateVersion7(), $"CSC {number}", "Course")).ToList();
        var sheet = new ConsolidatedMarksheet(new ProgrammeTermForReporting("", "", "BSC", "BSc", "Semester 1", [Amina], courses,
            courses.ConvertAll(course => new EnrollmentForReporting(course.OfferingId, Amina.StudentId))), [Issued(courses[0].OfferingId, Row("CSC/1", 65, "B"))]);

        var tables = sheet.Document("University", "today").Tables;
        Assert.Equal([11, 5], tables.Select(table => table.Columns.Count));
        Assert.All(tables, table => Assert.All(table.Rows, row => Assert.Equal(table.Columns.Count, row.Count)));
    }

    [Fact]
    public void TranscriptListsIssuedResultsByTerm()
    {
        var left = Guid.CreateVersion7();
        var student = new StudentRecordForReporting("CSC/1", "Amina", "BSc", [
            new(Networks, new DateOnly(2027, 1, 1), true), new(Algorithms, new DateOnly(2026, 9, 1), false), new(left, new DateOnly(2026, 9, 1), false)]);

        IssuedResults[] issued = [Issued(Networks, "Semester 2", Row("CSC/1", null, null)), Issued(Algorithms, "Semester 1", Row("CSC/1", 65, "B"), Row("CSC/2", 99, "A")),
            Issued(left, "Semester 1", Row("CSC/1", null, null))];

        // A course left without a result is not shown; one left with a result is.
        var full = Transcript.Document(student, issued, gradesOnly: false, "University", "today");
        Assert.NotNull(full);
        Assert.Equal(["Semester 1", "Semester 2"], full.Tables.Select(table => table.Heading));
        Assert.Equal(["CSC 301", "Algorithms", "65", "B", "Pass"], Assert.Single(full.Tables[0].Rows));
        Assert.Equal(["CSC 301", "Algorithms", "-", "-", "Missing"], Assert.Single(full.Tables[1].Rows));

        var grades = Transcript.Document(student, issued, gradesOnly: true, "University", "today");
        Assert.NotNull(grades);
        Assert.Equal(["CSC 301", "Algorithms", "B", "Pass"], Assert.Single(grades.Tables[0].Rows));
        Assert.DoesNotContain("Mark", grades.Tables[0].Columns.Select(column => column.Heading));

        Assert.Null(Transcript.Document(student, [], gradesOnly: false, "University", "today"));
    }

    [Fact]
    public void HtmlEncodesEveryValue()
    {
        const string script = "<script>alert(1)</script>";
        var html = ReportHtml.Body(new ReportDocument(script, script, [script], false, [new ReportTable(script, [new(script, 1)], [[script]])], [script], [script], script));
        Assert.DoesNotContain("<script", html + MarksheetHtml.Footer(script), StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public Task BuiltInZipHoldsEveryFile()
    {
        return AssertZipAsync(new BuiltInZipWriter());
    }

    [IronFact]
    public Task IronZipHoldsEveryFileAndLeavesNoneBehind()
    {
        return AssertZipAsync(new IronZipWriter(IronFactAttribute.Key));
    }

    private static async Task AssertZipAsync(IZipWriter writer)
    {
        var content = await writer.WriteAsync([new ZipItem("one.csv", Encoding.UTF8.GetBytes("first")), new ZipItem("two.csv", Encoding.UTF8.GetBytes("second"))], CancellationToken.None);
        using var archive = new ZipArchive(new MemoryStream(content));
        Assert.Equal(["one.csv", "two.csv"], archive.Entries.Select(entry => entry.FullName).Order(StringComparer.Ordinal));
        using var reader = new StreamReader(archive.GetEntry("two.csv")!.Open());
        Assert.Equal("second", await reader.ReadToEndAsync());
        Assert.Empty(Directory.GetDirectories(Path.GetTempPath(), "llaned-zip-*"));
    }

    private static ConsolidatedMarksheet Consolidated((Guid OfferingId, StudentForReporting Student)[] enrollments, params IssuedResults[] issued)
    {
        var algorithms = Guid.CreateVersion7();
        return new ConsolidatedMarksheet(new ProgrammeTermForReporting("Science", "Computing", "BSC", "BSc", "Semester 1", [Brian, Amina],
            [new(Networks, Guid.CreateVersion7(), "CSC 302", "Networks"), new(Algorithms, algorithms, "CSC 301", "Algorithms"), new(AlgorithmsB, algorithms, "CSC 301", "Algorithms")],
            enrollments.Select(item => new EnrollmentForReporting(item.OfferingId, item.Student.StudentId)).ToList()), issued);
    }

    private static StudentForReporting Student(string number, string name)
    {
        return new StudentForReporting(Guid.CreateVersion7(), number, name, null, null, null);
    }

    private static IssuedResults Issued(Guid offeringId, params MarksheetRow[] rows)
    {
        return Issued(offeringId, "Semester 1", rows);
    }

    private static IssuedResults Issued(Guid offeringId, string term, params MarksheetRow[] rows)
    {
        return new IssuedResults(offeringId, DateTimeOffset.UnixEpoch, new MarksheetContent(new MarksheetHeader("University", "Science", "Computing", "CSC 301", "Algorithms", term, "A"), Results(rows)));
    }

    private static MarksheetResults Results(params MarksheetRow[] rows)
    {
        return new MarksheetResults(30, [], [new MarksheetScale("Degree", 40, GradingScale.StartingFor("Degree").Bands)], rows);
    }

    private static MarksheetRow Row(string number, int? total, string? grade)
    {
        return new MarksheetRow(number, "Name", null, null, null, total, grade, total is null ? "Missing" : total >= 40 ? "Pass" : "Fail", null);
    }
}
