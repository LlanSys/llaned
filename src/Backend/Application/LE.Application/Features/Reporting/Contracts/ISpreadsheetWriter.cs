namespace LE.Application.Features.Reporting.Contracts;

/// <summary>Writes an Excel workbook. Text is always written as text, never as a formula.</summary>
public interface ISpreadsheetWriter
{
    byte[] Write(SpreadsheetDocument document);
}
