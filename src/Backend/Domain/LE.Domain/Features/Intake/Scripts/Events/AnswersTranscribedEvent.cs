using LE.Domain.Shared.Contracts.Common;

namespace LE.Domain.Features.Intake.Scripts.Events;

/// <summary>Answers were read from a script.</summary>
public sealed record AnswersTranscribedEvent(Guid ScriptId, Guid BatchId, int AnswerCount, string Extractor, DateTimeOffset OccurredAt) : IDomainEvent;
