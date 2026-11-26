using System;
using LE.Domain.Shared.Contracts.Common;

namespace LE.Domain.Features.ControlPlane.Tenants.Events;

public record TenantModuleRevokedDomainEvent(
    Guid TenantId,
    string ModuleKey,
    DateTimeOffset OccurredAt) : IDomainEvent;
