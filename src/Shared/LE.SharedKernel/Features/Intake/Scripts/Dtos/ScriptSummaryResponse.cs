namespace LE.SharedKernel.Features.Intake.Scripts.Dtos;

/// <summary>A script in a batch: file, status, matched student and open exceptions; for a student upload, whether it was late.</summary>
public sealed record ScriptSummaryResponse(
    Guid Id,
    Guid BatchId,
    string FileName,
    string Status,
    string? StatusDetail,
    Guid? StudentId,
    string? RegistrationNumber,
    string? StudentName,
    string? MatchMethod,
    int PageCount,
    int OpenExceptions,
    DateTimeOffset UploadedAt,
    bool IsLate = false,
    bool IsStudentUpload = false);
