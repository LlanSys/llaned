using LE.Domain.Shared.Contracts.Common;

namespace LE.Domain.Features.Assessment.Schemes.Events;

public sealed record MarkingSchemeRevisedEvent(Guid ExamId, int Version, string Reason, DateTimeOffset OccurredAt) : IDomainEvent;
