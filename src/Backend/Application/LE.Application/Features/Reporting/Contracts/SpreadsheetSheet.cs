namespace LE.Application.Features.Reporting.Contracts;

/// <summary>A sheet with a heading row. Cells are text, whole numbers, decimals or empty.</summary>
public sealed record SpreadsheetSheet(string Name, IReadOnlyList<SpreadsheetColumn> Columns, IReadOnlyList<IReadOnlyList<object?>> Rows);
