namespace LE.SharedKernel.Features.Assessment.Schemes.Dtos;

public sealed class RubricCriterionRequest
{
    public Guid QuestionId { get; set; }
    public Guid? PartId { get; set; }
    public string Description { get; set; } = string.Empty;
    public decimal MaxMarks { get; set; } = 1;
    public string? LevelDescriptors { get; set; }
}
