using LE.Domain.Features.IAM.Contracts;
using LE.Domain.Shared.Contracts;
using LE.Domain.Shared.Contracts.Common;
using System;
using System.Collections.Generic;
using System.Text;

namespace LE.Domain.Features.IAM.Users.Events;

public sealed record UserLogoutEvent(string AppUserId, string? SessionId, DateTimeOffset OccurredAt) : IDomainEvent;
