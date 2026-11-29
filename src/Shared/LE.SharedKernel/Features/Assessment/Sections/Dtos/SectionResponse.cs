using LE.SharedKernel.Features.Assessment.Questions.Dtos;

namespace LE.SharedKernel.Features.Assessment.Sections.Dtos;

public sealed record SectionResponse(
    Guid Id,
    int Order,
    string Title,
    string? Instructions,
    int? RequiredAnswers,
    decimal AvailableMarks,
    IReadOnlyList<QuestionResponse> Questions);
