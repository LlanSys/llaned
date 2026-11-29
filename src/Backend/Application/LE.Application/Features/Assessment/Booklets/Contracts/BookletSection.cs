namespace LE.Application.Features.Assessment.Booklets.Contracts;

public sealed record BookletSection(string Title, string? Instructions, int? RequiredAnswers, int QuestionCount, IReadOnlyList<BookletQuestion> Questions);
