using LE.Domain.Shared.Contracts.Common;

namespace LE.Domain.Features.Assessment.Exams.Events;

public sealed record ExamPublishedEvent(Guid ExamId, Guid CourseOfferingId, int SchemeVersion, DateTimeOffset OccurredAt) : IDomainEvent;
