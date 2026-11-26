using LE.Domain.Shared.Contracts.Common;

namespace LE.Domain.Features.IAM.Users.Events;

public sealed record AppUserAccessGrantedEvent(string Id, Guid TenantId, string GrantedBy, DateTimeOffset OccurredAt) : IDomainEvent;
