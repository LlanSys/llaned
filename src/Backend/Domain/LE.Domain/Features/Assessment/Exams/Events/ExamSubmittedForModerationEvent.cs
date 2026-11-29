using LE.Domain.Shared.Contracts.Common;

namespace LE.Domain.Features.Assessment.Exams.Events;

public sealed record ExamSubmittedForModerationEvent(Guid ExamId, Guid CourseOfferingId, string ActorId, DateTimeOffset OccurredAt) : IDomainEvent;
