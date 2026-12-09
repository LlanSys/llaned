using IronXL;
using LE.Application.Features.Reporting.Contracts;

namespace LE.Infrastructure.Features.Reporting;

/// <summary>Writes workbooks with IronXL. It turns text like "=1+1" into a formula, so such text gets a leading apostrophe.</summary>
internal sealed class IronXlSpreadsheetWriter : ISpreadsheetWriter
{
    public IronXlSpreadsheetWriter(string key)
    {
        License.LicenseKey = key;
    }

    public byte[] Write(SpreadsheetDocument document)
    {
        ArgumentNullException.ThrowIfNull(document);
        var workbook = WorkBook.Create(ExcelFileFormat.XLSX);

        foreach (var sheet in document.Sheets)
        {
            var worksheet = workbook.CreateWorkSheet(sheet.Name);

            for (var column = 0; column < sheet.Columns.Count; column++)
            {
                Set(worksheet, 0, column, sheet.Columns[column].Heading);
                worksheet.GetCellAt(0, column).Style.Font.Bold = true;

                // Excel measures widths in 256ths of a character.
                worksheet.GetColumn(column).Width = sheet.Columns[column].Width * 256;
            }

            for (var row = 0; row < sheet.Rows.Count; row++)
            {
                for (var column = 0; column < sheet.Rows[row].Count; column++)
                {
                    Set(worksheet, row + 1, column, sheet.Rows[row][column]);
                }
            }

            worksheet.CreateFreezePane(0, 1);
        }

        return workbook.ToByteArray();
    }

    private static void Set(WorkSheet sheet, int row, int column, object? value)
    {
        switch (value)
        {
            case null:
                break;
            case string text:
                sheet.SetCellValue(row, column, text.Length > 0 && text.TrimStart() is ['=' or '+' or '-' or '@', ..] ? "'" + text : text);
                break;
            case int number:
                sheet.SetCellValue(row, column, number);
                break;
            case decimal number:
                sheet.SetCellValue(row, column, number);
                break;
            default:
                throw new ArgumentException($"A spreadsheet cell cannot hold {value.GetType().Name}.", nameof(value));
        }
    }
}
