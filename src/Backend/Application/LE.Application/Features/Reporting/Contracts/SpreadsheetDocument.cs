namespace LE.Application.Features.Reporting.Contracts;

public sealed record SpreadsheetDocument(IReadOnlyList<SpreadsheetSheet> Sheets);
