using LE.Domain.Features.Assessment.Questions.Enums;

namespace LE.Domain.Features.Assessment.Questions.Entities;

public sealed record PartDraft(
    string Label,
    string Stem,
    decimal MaxMarks,
    QuestionType Type,
    IReadOnlyList<string> Options,
    IReadOnlyList<PartDraft> Children);
