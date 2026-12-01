using LE.Domain.Features.Grading.Scripts.Enums;

namespace LE.Domain.Features.Grading.Scripts.Entities;

/// <summary>One gradable target's result, assembled from the scheme and the model's reading.</summary>
public sealed record AnswerGradeDraft(
    Guid QuestionId,
    Guid? PartId,
    string Label,
    GradingMethod Method,
    string? Reading,
    string? ChosenOptions,
    decimal Score,
    decimal MaxMarks,
    decimal Confidence,
    bool HasDiagram,
    string? PageRefs,
    bool NeedsReview,
    string? ReviewReason,
    IReadOnlyList<CriterionScoreDraft> Criteria);
