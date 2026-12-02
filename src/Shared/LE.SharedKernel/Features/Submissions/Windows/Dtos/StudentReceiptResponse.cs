namespace LE.SharedKernel.Features.Submissions.Windows.Dtos;

/// <summary>
/// The receipt for one of the student's uploads: file, time, pages, size, the first 12 characters of its SHA-256,
/// where it stands (the same values as StudentWindowResponse.SubmissionStatus, or Replaced) and whether it was late.
/// </summary>
public sealed record StudentReceiptResponse(
    Guid ScriptId,
    Guid WindowId,
    string FileName,
    DateTimeOffset UploadedAt,
    int PageCount,
    long SizeBytes,
    string ShortChecksum,
    string Status,
    bool IsLate,
    string? Detail);
