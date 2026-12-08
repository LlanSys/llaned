namespace LE.Application.Features.Grading.Review;

/// <summary>The grade of one answer: what was read, the suggested score and why it was flagged.</summary>
public sealed record AnswerForReview(
    Guid QuestionId,
    Guid? PartId,
    string? Reading,
    string? ChosenOptions,
    decimal Score,
    decimal Confidence,
    string? PageRefs,
    bool IsFlagged,
    string? FlagReason,
    IReadOnlyList<CriterionForReview> Criteria);
