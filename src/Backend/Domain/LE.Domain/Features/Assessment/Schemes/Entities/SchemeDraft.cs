namespace LE.Domain.Features.Assessment.Schemes.Entities;

public sealed record SchemeDraft(IReadOnlyList<AnswerDraft> Answers, IReadOnlyList<CriterionDraft> Criteria);
