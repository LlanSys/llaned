namespace LE.SharedKernel.Features.Review.Batches.Dtos;

/// <summary>A script as listed in its batch. Status is Open or Approved.</summary>
public sealed record ReviewScriptSummaryResponse(
    Guid Id,
    string? RegistrationNumber,
    string? StudentName,
    string Status,
    decimal TotalMarks,
    decimal MaxMarks,
    int Flags,
    int MissingMarks,
    bool IsLate,
    bool HasNewGrade,
    bool InSample);
