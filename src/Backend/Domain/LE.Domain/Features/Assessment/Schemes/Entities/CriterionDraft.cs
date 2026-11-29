namespace LE.Domain.Features.Assessment.Schemes.Entities;

public sealed record CriterionDraft(Guid QuestionId, Guid? PartId, string Description, decimal MaxMarks, string? LevelDescriptors);
