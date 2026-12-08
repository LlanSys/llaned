namespace LE.SharedKernel.Features.Review.Scripts.Dtos;

/// <summary>One rubric criterion's suggested score and the AI's reason. Staff only.</summary>
public sealed record ReviewCriterionResponse(string Description, decimal Score, decimal MaxMarks, string Reason);
