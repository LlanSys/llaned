using LE.Domain.Features.Intake.Scripts.Enums;

namespace LE.Application.Features.Intake.Common;

/// <summary>A script projected for lists, with its open exception count.</summary>
internal sealed record ScriptRow(
    Guid Id,
    Guid BatchId,
    string FileName,
    ScriptStatus Status,
    string? StatusDetail,
    Guid? StudentId,
    string? RegistrationNumber,
    MatchMethod? MatchMethod,
    int PageCount,
    int OpenExceptions,
    DateTimeOffset UploadedAt,
    Guid? SubmittedByStudentId = null,
    bool IsLate = false);
