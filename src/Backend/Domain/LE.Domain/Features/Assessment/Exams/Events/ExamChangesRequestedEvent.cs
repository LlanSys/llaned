using LE.Domain.Shared.Contracts.Common;

namespace LE.Domain.Features.Assessment.Exams.Events;

public sealed record ExamChangesRequestedEvent(Guid ExamId, Guid CourseOfferingId, string ActorId, string Comment, DateTimeOffset OccurredAt) : IDomainEvent;
