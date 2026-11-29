namespace LE.Application.Features.Assessment.Booklets.Contracts;

/// <summary>A question or part with its answer area. AnswerLines is 0 for choice questions (options are ticked).</summary>
public sealed record BookletQuestion(
    string Label,
    string Stem,
    decimal Marks,
    string Type,
    IReadOnlyList<string> Options,
    int AnswerLines,
    IReadOnlyList<BookletQuestion> Parts);
