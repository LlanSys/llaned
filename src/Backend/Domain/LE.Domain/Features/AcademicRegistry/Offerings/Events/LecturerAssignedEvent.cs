using LE.Domain.Features.AcademicRegistry.Offerings.Enums;
using LE.Domain.Shared.Contracts.Common;

namespace LE.Domain.Features.AcademicRegistry.Offerings.Events;

public sealed record LecturerAssignedEvent(
    Guid OfferingId,
    string UserId,
    LecturerRole Role,
    DateTimeOffset OccurredAt) : IDomainEvent;
