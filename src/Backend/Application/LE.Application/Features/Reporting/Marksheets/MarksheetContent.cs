namespace LE.Application.Features.Reporting.Marksheets;

/// <summary>Everything on a marksheet. Issuing keeps a copy of it.</summary>
public sealed record MarksheetContent(MarksheetHeader Header, MarksheetResults Results);
