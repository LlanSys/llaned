namespace LE.Domain.Features.Assessment.Schemes.Entities;

public sealed record AnswerDraft(
    Guid QuestionId,
    Guid? PartId,
    IReadOnlyList<string> CorrectOptions,
    bool AllowPartialCredit,
    IReadOnlyList<string> AcceptedAnswers,
    bool CaseSensitive,
    decimal? NumericValue,
    decimal? Tolerance,
    string? Unit,
    string? ModelAnswer);
