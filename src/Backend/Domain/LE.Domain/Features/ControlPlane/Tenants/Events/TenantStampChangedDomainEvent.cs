using System;
using LE.Domain.Shared.Contracts.Common;

namespace LE.Domain.Features.ControlPlane.Tenants.Events;

public record TenantStampChangedDomainEvent(
    Guid TenantId,
    Guid? OldStampId,
    Guid NewStampId,
    DateTimeOffset OccurredAt) : IDomainEvent;
