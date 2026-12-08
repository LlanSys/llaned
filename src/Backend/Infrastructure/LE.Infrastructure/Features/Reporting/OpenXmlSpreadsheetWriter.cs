using System.Globalization;
using DocumentFormat.OpenXml;
using DocumentFormat.OpenXml.Packaging;
using DocumentFormat.OpenXml.Spreadsheet;
using LE.Application.Features.Reporting.Contracts;

namespace LE.Infrastructure.Features.Reporting;

/// <summary>Writes workbooks with Microsoft's Open XML SDK. Text goes in as inline strings, which Excel never runs as formulas.</summary>
internal sealed class OpenXmlSpreadsheetWriter : ISpreadsheetWriter
{
    private const uint HeadingStyle = 1;

    public byte[] Write(LE.Application.Features.Reporting.Contracts.SpreadsheetDocument document)
    {
        ArgumentNullException.ThrowIfNull(document);
        using var stream = new MemoryStream();

        using (var package = DocumentFormat.OpenXml.Packaging.SpreadsheetDocument.Create(stream, SpreadsheetDocumentType.Workbook))
        {
            var workbook = package.AddWorkbookPart();
            workbook.AddNewPart<WorkbookStylesPart>().Stylesheet = Styles();
            var sheets = new Sheets();

            for (var index = 0; index < document.Sheets.Count; index++)
            {
                var part = workbook.AddNewPart<WorksheetPart>();
                part.Worksheet = ToWorksheet(document.Sheets[index]);
                sheets.Append(new Sheet { Id = workbook.GetIdOfPart(part), SheetId = (uint)index + 1, Name = document.Sheets[index].Name });
            }

            workbook.Workbook = new Workbook(sheets);
        }

        return stream.ToArray();
    }

    private static Worksheet ToWorksheet(SpreadsheetSheet sheet)
    {
        var columns = new Columns(sheet.Columns.Select((column, index) =>
            new Column { Min = (uint)index + 1, Max = (uint)index + 1, Width = column.Width, CustomWidth = true }));

        var heading = new Pane { VerticalSplit = 1, TopLeftCell = "A2", ActivePane = PaneValues.BottomLeft, State = PaneStateValues.Frozen };
        var data = new SheetData(new Row(sheet.Columns.Select(column => ToCell(column.Heading, HeadingStyle))));
        data.Append(sheet.Rows.Select(row => new Row(row.Select(value => ToCell(value, 0)))));

        return new Worksheet(new SheetViews(new SheetView(heading) { WorkbookViewId = 0 }), columns, data);
    }

    private static Cell ToCell(object? value, uint style)
    {
        return value switch
        {
            null => new Cell { StyleIndex = style },
            int or decimal => new Cell(new CellValue(string.Create(CultureInfo.InvariantCulture, $"{value:0.####}")))
            {
                StyleIndex = style,
                DataType = CellValues.Number
            },
            string text => new Cell(new InlineString(new Text(Clean(text)) { Space = SpaceProcessingModeValues.Preserve }))
            {
                StyleIndex = style,
                DataType = CellValues.InlineString
            },
            _ => throw new ArgumentException($"A spreadsheet cell cannot hold {value.GetType().Name}.", nameof(value))
        };
    }

    /// <summary>Drops control characters that XML cannot hold, so an odd name never stops a download.</summary>
    private static string Clean(string text)
    {
        return string.Concat(text.Where(character => !char.IsControl(character) || character is '\t' or '\n' or '\r'));
    }

    private static Stylesheet Styles()
    {
        return new Stylesheet(
            new Fonts(new Font(new FontSize { Val = 11 }, new FontName { Val = "Calibri" }), new Font(new Bold(), new FontSize { Val = 11 }, new FontName { Val = "Calibri" })),
            new Fills(new Fill(new PatternFill { PatternType = PatternValues.None }), new Fill(new PatternFill { PatternType = PatternValues.Gray125 })),
            new Borders(new Border()),
            new CellStyleFormats(new CellFormat()),
            new CellFormats(new CellFormat { FormatId = 0 }, new CellFormat { FormatId = 0, FontId = 1, ApplyFont = true }));
    }
}
