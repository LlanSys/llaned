namespace LE.SharedKernel.Features.Assessment.Questions.Dtos;

/// <summary>A question or leaf part the marking scheme must cover.</summary>
public sealed record GradableTargetResponse(
    Guid QuestionId,
    Guid? PartId,
    string Label,
    string Type,
    decimal MaxMarks,
    IReadOnlyList<string> OptionLabels);
