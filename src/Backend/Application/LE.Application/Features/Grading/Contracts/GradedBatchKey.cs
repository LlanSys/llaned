namespace LE.Application.Features.Grading.Contracts;

/// <summary>A batch and the exam it was sat for.</summary>
public readonly record struct GradedBatchKey(Guid BatchId, Guid ExamId);
