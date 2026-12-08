namespace LE.Domain.Features.Reporting.Results;

/// <summary>One final mark a student has in an exam.</summary>
public sealed record ResultMark(Guid ExamId, decimal Marks, decimal MaxMarks);
