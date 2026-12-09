namespace LE.Application.Features.Reporting.Contracts;

/// <summary>A report to print: headings, tables, notes and signature lines.</summary>
public sealed record ReportDocument(
    string University,
    string Title,
    IReadOnlyList<string> Lines,
    bool Landscape,
    IReadOnlyList<ReportTable> Tables,
    IReadOnlyList<string> Notes,
    IReadOnlyList<string> Signatories,
    string Footer);
