namespace LE.Application.Features.Reporting.Marksheets;

/// <summary>A marksheet to print. Without a version it is a draft and says so.</summary>
public sealed record MarksheetDocument(MarksheetContent Content, int? Version, string? IssuedOn)
{
    public bool IsDraft => Version is null;
}
