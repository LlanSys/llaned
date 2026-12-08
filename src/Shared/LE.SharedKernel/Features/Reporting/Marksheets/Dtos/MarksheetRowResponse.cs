namespace LE.SharedKernel.Features.Reporting.Marksheets.Dtos;

/// <summary>One student's result. Status is Pass, Fail, Missing or Unclear; the last two have no total or grade.</summary>
public sealed record MarksheetRowResponse(
    string RegistrationNumber,
    string FullName,
    decimal? Cat,
    decimal? Exam,
    decimal? Supplementary,
    int? Total,
    string? Grade,
    string Status,
    string? Note);
