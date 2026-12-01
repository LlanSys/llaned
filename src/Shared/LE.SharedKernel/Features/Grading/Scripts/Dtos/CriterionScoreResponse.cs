namespace LE.SharedKernel.Features.Grading.Scripts.Dtos;

public sealed record CriterionScoreResponse(int Order, string Description, decimal Score, decimal MaxMarks, string Reason);
