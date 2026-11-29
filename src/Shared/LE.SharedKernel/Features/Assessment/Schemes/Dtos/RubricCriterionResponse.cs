namespace LE.SharedKernel.Features.Assessment.Schemes.Dtos;

public sealed record RubricCriterionResponse(
    Guid QuestionId,
    Guid? PartId,
    int Order,
    string Description,
    decimal MaxMarks,
    string? LevelDescriptors);
