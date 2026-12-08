namespace LE.Application.Features.Grading.Review;

/// <summary>One rubric criterion's score and the model's reason.</summary>
public sealed record CriterionForReview(int Order, string Description, decimal Score, decimal MaxMarks, string Reason);
