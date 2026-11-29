namespace LE.SharedKernel.Features.Assessment.Questions.Dtos;

public sealed record PartResponse(
    Guid Id,
    string Label,
    string Stem,
    decimal MaxMarks,
    string Type,
    IReadOnlyList<OptionResponse> Options,
    IReadOnlyList<PartResponse> Children);
