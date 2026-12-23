namespace LE.SharedKernel.Features.Review.SecondMarkings.Dtos;

/// <summary>A rubric criterion from the marking scheme.</summary>
public sealed record SecondMarkCriterionResponse(string Description, decimal MaxMarks);
