namespace LE.Domain.Features.Reporting.Results;

/// <summary>
/// A student's result in a course. Cat and Exam are the marks they add to the total (out of the CAT and exam weights);
/// Supplementary is a percentage. Total and Grade are empty when the result is missing or unclear.
/// </summary>
public sealed record CourseResult(decimal? Cat, decimal? Exam, decimal? Supplementary, int? Total, string? Grade, ResultStatus Status, string? Note);
