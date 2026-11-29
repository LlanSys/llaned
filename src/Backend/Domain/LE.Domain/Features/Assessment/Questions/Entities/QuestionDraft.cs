using LE.Domain.Features.Assessment.Questions.Enums;

namespace LE.Domain.Features.Assessment.Questions.Entities;

public sealed record QuestionDraft(
    string Number,
    int Order,
    QuestionType Type,
    string Stem,
    decimal MaxMarks,
    IReadOnlyList<string> Options,
    IReadOnlyList<PartDraft> Parts);
