using LE.Domain.Shared.Contracts.Common;

namespace LE.Domain.Features.Intake.Scripts.Events;

/// <summary>A script was tied to a student by QR, registration number or a person.</summary>
public sealed record ScriptMatchedEvent(Guid ScriptId, Guid BatchId, Guid StudentId, string Method, DateTimeOffset OccurredAt) : IDomainEvent;
