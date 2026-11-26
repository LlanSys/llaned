using LE.Domain.Features.IAM.Contracts;
using LE.Domain.Shared.Contracts;
using LE.Domain.Shared.Contracts.Common;
using System;
using System.Collections.Generic;
using System.Text;

namespace LE.Application.Features.IAM.Users.IntegrationEvents;

internal sealed record AppUserCreatedIntegrationEvent(
    string UserId,
    Guid TenantId,
    string UserName,
    string FullName,
    string Email,
    DateTimeOffset OccurredAt) : IIntegrationEvent;
