namespace LE.Application.Features.Review.Reporting;

/// <summary>One student's mark in one exam, from a batch whose marks are final.</summary>
public sealed record FinalMark(Guid StudentId, Guid ExamId, decimal TotalMarks, decimal MaxMarks);
