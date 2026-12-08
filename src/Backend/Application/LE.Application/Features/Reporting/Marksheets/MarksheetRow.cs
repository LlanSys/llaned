namespace LE.Application.Features.Reporting.Marksheets;

public sealed record MarksheetRow(
    string RegistrationNumber,
    string FullName,
    decimal? Cat,
    decimal? Exam,
    decimal? Supplementary,
    int? Total,
    string? Grade,
    string Status,
    string? Note);
