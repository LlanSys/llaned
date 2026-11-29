using LE.Domain.Shared.Contracts.Common;

namespace LE.Domain.Features.Intake.Batches.Events;

/// <summary>Every script in a submitted batch is ready (or excluded); Grading can take it.</summary>
public sealed record BatchReadyForGradingEvent(Guid BatchId, Guid ExamId, int SchemeVersion, int ReadyScripts, DateTimeOffset OccurredAt) : IDomainEvent;
