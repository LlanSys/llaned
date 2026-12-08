namespace LE.SharedKernel.Features.Review.Scripts.Dtos;

/// <summary>One answer: the suggestion and why, beside the lecturer's decision (Pending, Accepted or Overridden).</summary>
public sealed record ReviewAnswerResponse(
    Guid Id,
    string Label,
    decimal MaxMarks,
    decimal? SuggestedMark,
    bool IsFlagged,
    string? FlagReason,
    decimal? FinalMark,
    string Decision,
    string? InternalReason,
    string? StudentComment,
    string? Reading,
    string? ChosenOptions,
    decimal? Confidence,
    string? PageRefs,
    IReadOnlyList<ReviewCriterionResponse> Criteria);
