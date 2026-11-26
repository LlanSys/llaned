using LE.Domain.Features.IAM.Contracts;
using LE.Domain.Shared.Contracts;
using LE.Domain.Shared.Contracts.Common;
using LE.Domain.Features.IAM.Users.Enums;
using System;
using System.Collections.Generic;
using System.Text;

namespace LE.Domain.Features.IAM.Users.Events;

public sealed record RequestPasswordResetEvent(
    Guid UserId,
    string FirstName,
    string PhoneNumber,
    string ValidationCode,
    string Email,
    string ResetToken,
    string ResetUrl,
    MfaChannel PreferredChannel,
    DateTimeOffset OccurredAt) : IDomainEvent;
