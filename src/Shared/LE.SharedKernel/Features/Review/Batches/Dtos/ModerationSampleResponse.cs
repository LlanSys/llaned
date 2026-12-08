namespace LE.SharedKernel.Features.Review.Batches.Dtos;

/// <summary>A script in the current moderation sample. Verdict is Pending, Agree or Query.</summary>
public sealed record ModerationSampleResponse(
    Guid ScriptId,
    string? RegistrationNumber,
    string? StudentName,
    decimal TotalMarks,
    decimal MaxMarks,
    string Verdict,
    string? Comment,
    bool IsAdded);
