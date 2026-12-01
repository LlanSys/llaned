namespace LE.Domain.Features.Grading.Scripts.Entities;

/// <summary>A rubric criterion's score: its order within the target's rubric, description, score, maximum and reason.</summary>
public sealed record CriterionScoreDraft(int Order, string Description, decimal Score, decimal MaxMarks, string Reason);
