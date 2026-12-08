namespace LE.Domain.Features.Review.Scripts.Entities;

/// <summary>One gradable target and the suggestion grading made for it, if any.</summary>
public sealed record AnswerReviewSource(
    Guid QuestionId,
    Guid? PartId,
    string Label,
    decimal MaxMarks,
    decimal? SuggestedMark,
    bool IsFlagged);
