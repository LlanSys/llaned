namespace LE.SharedKernel.Features.Submissions.Marks.Dtos;

/// <summary>A student's mark for one question and the lecturer's comment to them.</summary>
public sealed record StudentAnswerMarkResponse(string Label, decimal Marks, decimal MaxMarks, string? Comment);
