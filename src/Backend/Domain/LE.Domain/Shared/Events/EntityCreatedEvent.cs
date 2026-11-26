using LE.Domain.Features.IAM.Contracts;
using LE.Domain.Shared.Contracts;
using LE.Domain.Shared.Contracts.Common;
using System;
using System.Collections.Generic;
using System.Text;

namespace LE.Domain.Shared.Events;

public sealed record EntityCreatedEvent(DateTimeOffset OccurredAt) : IDomainEvent;
