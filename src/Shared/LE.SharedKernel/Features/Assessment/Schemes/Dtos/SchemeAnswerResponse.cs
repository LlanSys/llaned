namespace LE.SharedKernel.Features.Assessment.Schemes.Dtos;

public sealed record SchemeAnswerResponse(
    Guid QuestionId,
    Guid? PartId,
    string Kind,
    IReadOnlyList<string> CorrectOptions,
    bool AllowPartialCredit,
    IReadOnlyList<string> AcceptedAnswers,
    bool CaseSensitive,
    decimal? NumericValue,
    decimal? Tolerance,
    string? Unit,
    string? ModelAnswer);
