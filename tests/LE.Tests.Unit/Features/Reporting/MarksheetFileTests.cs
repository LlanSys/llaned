using LE.Application.Features.Reporting.Contracts;
using LE.Application.Features.Reporting.Marksheets;
using LE.Domain.Features.Reporting.Results;
using LE.Infrastructure.Features.Reporting;
using LE.Tests.Unit.Features.Documents;
using DocumentFormat.OpenXml.Spreadsheet;
using Xlsx = DocumentFormat.OpenXml.Packaging.SpreadsheetDocument;

namespace LE.Tests.Unit.Features.Reporting;

public sealed class MarksheetFileTests
{
    private static readonly string[] Dangerous = ["=HYPERLINK(1)", "+1+1", "-1", "@SUM(1)", " =1+1", "\t=1+1"];

    [Fact]
    public void HtmlEncodesEveryValueAndMarksDrafts()
    {
        var draft = MarksheetHtml.Body(Document("<script>alert(1)</script>", version: null));
        Assert.DoesNotContain("<script", draft, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("&lt;script&gt;", draft, StringComparison.Ordinal);
        Assert.Contains("DRAFT MARKSHEET", draft, StringComparison.Ordinal);

        var issued = Document("Jane", version: 2);
        Assert.DoesNotContain("DRAFT", MarksheetHtml.Body(issued), StringComparison.Ordinal);
        Assert.Contains("Version 2", MarksheetHtml.Footer(issued), StringComparison.Ordinal);
        Assert.Contains("Page {page} of {total-pages}", MarksheetHtml.Footer(issued), StringComparison.Ordinal);
    }

    [Fact]
    public void OpenXmlNeverWritesFormulas()
    {
        AssertSafe(new OpenXmlSpreadsheetWriter());
    }

    [IronFact]
    public void IronXlNeverWritesFormulas()
    {
        AssertSafe(new IronXlSpreadsheetWriter(IronFactAttribute.Key));
    }

    private static void AssertSafe(ISpreadsheetWriter writer)
    {
        var rows = Dangerous.Append("00123").Select(IReadOnlyList<object?> (text) => [text, 20.5m, 7, null]).ToList();
        var content = writer.Write(new SpreadsheetDocument([new SpreadsheetSheet("Marks", [new("Name", 24), new("CAT", 10), new("Total", 10), new("Note", 10)], rows)]));

        using var stream = new MemoryStream(content);
        using var workbook = Xlsx.Open(stream, isEditable: false);
        var sheet = Assert.Single(workbook.WorkbookPart!.Workbook!.Descendants<Sheet>());
        Assert.Equal("Marks", sheet.Name);
        var data = workbook.WorkbookPart.WorksheetParts.Single().Worksheet!.Descendants<Row>().ToList();
        Assert.Equal(rows.Count + 1, data.Count);
        Assert.Empty(data.SelectMany(row => row.Descendants<CellFormula>()));

        Assert.All(data.Skip(1), row =>
        {
            var cells = row.Elements<Cell>().ToList();
            Assert.Contains(cells[0].DataType!.Value, new[] { CellValues.InlineString, CellValues.SharedString });
            Assert.Equal(("20.5", "7"), (cells[1].InnerText, cells[2].InnerText));
        });
    }

    private static MarksheetDocument Document(string name, int? version)
    {
        var results = new MarksheetResults(30, [new MarksheetExam(Guid.Empty, "Main", "MainExam")], [new MarksheetScale("Degree", 40, GradingScale.StartingFor("Degree").Bands)],
            [new MarksheetRow("CSC/1", name, 20m, 45m, null, 65, "B", "Pass", null)]);

        return new MarksheetDocument(new MarksheetContent(new MarksheetHeader("University", "Science", "Computing", "CSC 301", "Algorithms", "Semester 1", "A"), results),
            version, version is null ? null : "09 Dec 2026");
    }
}
