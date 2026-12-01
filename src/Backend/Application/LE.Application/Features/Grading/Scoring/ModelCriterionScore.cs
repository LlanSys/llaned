namespace LE.Application.Features.Grading.Scoring;

/// <summary>The model's score for a rubric criterion, by its 1-based number in the prompt, with a one-line reason.</summary>
public sealed record ModelCriterionScore(int Criterion, decimal Score, string Reason);
