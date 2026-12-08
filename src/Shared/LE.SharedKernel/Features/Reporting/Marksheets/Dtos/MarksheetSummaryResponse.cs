namespace LE.SharedKernel.Features.Reporting.Marksheets.Dtos;

/// <summary>An offering the user may see marksheets for, with its latest issued copy.</summary>
public sealed record MarksheetSummaryResponse(
    Guid OfferingId,
    string CourseCode,
    string CourseTitle,
    Guid TermId,
    string TermName,
    string GroupCode,
    int? IssuedVersion,
    DateTimeOffset? IssuedAt);
