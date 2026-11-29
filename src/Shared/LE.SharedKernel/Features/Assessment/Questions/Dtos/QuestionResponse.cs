namespace LE.SharedKernel.Features.Assessment.Questions.Dtos;

public sealed record QuestionResponse(
    Guid Id,
    string Number,
    int Order,
    string Type,
    string Stem,
    decimal MaxMarks,
    IReadOnlyList<OptionResponse> Options,
    IReadOnlyList<PartResponse> Parts);
