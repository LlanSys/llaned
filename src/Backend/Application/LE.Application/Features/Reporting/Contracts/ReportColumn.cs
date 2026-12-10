namespace LE.Application.Features.Reporting.Contracts;

/// <summary>Weight is the column's share of the page width.</summary>
public sealed record ReportColumn(string Heading, int Weight);
