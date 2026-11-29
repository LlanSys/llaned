namespace LE.SharedKernel.Features.Assessment.Schemes.Dtos;

public sealed record SchemeResponse(
    int Version,
    string Status,
    string? Reason,
    string AuthoredBy,
    DateTimeOffset AuthoredAt,
    IReadOnlyList<SchemeAnswerResponse> Answers,
    IReadOnlyList<RubricCriterionResponse> Criteria);
