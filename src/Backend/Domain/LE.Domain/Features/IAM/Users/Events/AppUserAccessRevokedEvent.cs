using LE.Domain.Shared.Contracts.Common;

namespace LE.Domain.Features.IAM.Users.Events;

public sealed record AppUserAccessRevokedEvent(string Id, Guid TenantId, string RevokedBy, string RevokeReason, DateTimeOffset OccurredAt) : IDomainEvent;
