using LE.Domain.Shared.Contracts.Common;

namespace LE.Domain.Features.AcademicRegistry.Students.Events;

public sealed record RosterImportedEvent(
    Guid RosterImportId,
    Guid OfferingId,
    int Created,
    int Updated,
    int Enrolled,
    DateTimeOffset OccurredAt) : IDomainEvent;
