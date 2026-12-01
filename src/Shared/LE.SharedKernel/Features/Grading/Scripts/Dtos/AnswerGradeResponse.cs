namespace LE.SharedKernel.Features.Grading.Scripts.Dtos;

/// <summary>One gradable target's result: reading, chosen options, score, confidence, diagram flag and review reason.</summary>
public sealed record AnswerGradeResponse(
    Guid QuestionId,
    Guid? PartId,
    string Label,
    string Method,
    string? Reading,
    string? ChosenOptions,
    decimal Score,
    decimal MaxMarks,
    decimal Confidence,
    bool HasDiagram,
    string? PageRefs,
    bool NeedsReview,
    string? ReviewReason,
    IReadOnlyList<CriterionScoreResponse> Criteria);
