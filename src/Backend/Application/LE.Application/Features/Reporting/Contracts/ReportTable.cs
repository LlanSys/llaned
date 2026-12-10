namespace LE.Application.Features.Reporting.Contracts;

public sealed record ReportTable(string? Heading, IReadOnlyList<ReportColumn> Columns, IReadOnlyList<IReadOnlyList<string>> Rows);
