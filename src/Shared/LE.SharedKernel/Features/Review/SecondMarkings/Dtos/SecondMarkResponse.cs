namespace LE.SharedKernel.Features.Review.SecondMarkings.Dtos;

/// <summary>One answer's marks and what the marking scheme says about it. Marks the user may not see yet are null.</summary>
public sealed record SecondMarkResponse(
    Guid AnswerId,
    string Label,
    decimal MaxMarks,
    decimal? FirstMark,
    decimal? Mark,
    string? Comment,
    decimal? ProposedMark,
    decimal? SettledMark,
    string? ModelAnswer,
    IReadOnlyList<SecondMarkCriterionResponse> Criteria);
