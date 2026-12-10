using LE.Application.Features.Reporting.Marksheets;

namespace LE.Application.Features.Reporting.Reports;

/// <summary>An offering's latest issued marksheet.</summary>
public sealed record IssuedResults(Guid OfferingId, DateTimeOffset IssuedAt, MarksheetContent Content);
