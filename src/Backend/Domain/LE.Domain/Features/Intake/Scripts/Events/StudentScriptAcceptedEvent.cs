using LE.Domain.Shared.Contracts.Common;

namespace LE.Domain.Features.Intake.Scripts.Events;

/// <summary>A student's own upload passed the safety scan; the student gets an email receipt.</summary>
public sealed record StudentScriptAcceptedEvent(
    Guid ScriptId,
    Guid BatchId,
    Guid StudentId,
    string FileName,
    int PageCount,
    string Sha256,
    bool IsLate,
    DateTimeOffset UploadedAt,
    DateTimeOffset OccurredAt) : IDomainEvent;
