using LE.Domain.Features.Assessment.Questions.Enums;

namespace LE.Domain.Features.Assessment.Questions.Entities;

/// <summary>Something a marking scheme must cover: a non-structured question, or a leaf part.</summary>
public sealed record GradableTarget(
    Guid QuestionId,
    Guid? PartId,
    string Label,
    QuestionType Type,
    decimal MaxMarks,
    IReadOnlyList<string> OptionLabels);
