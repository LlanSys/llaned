using LE.Domain.Features.Intake.Scripts.Enums;

namespace LE.Application.Features.Intake.Students;

/// <summary>One of a student's own uploads, projected for receipts.</summary>
public sealed record StudentUploadRow(
    Guid Id,
    Guid BatchId,
    string FileName,
    ScriptStatus Status,
    DateTimeOffset UploadedAt,
    int PageCount,
    long SizeBytes,
    string Sha256,
    bool IsLate,
    bool FailedScan);
