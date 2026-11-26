using LE.Domain.Shared.Contracts.Common;
using LE.Domain.Shared.ValueObjects;
using MediatR;

namespace LE.Domain.Features.Shared.Payments.Events;

public sealed record PaymentCompletedEvent(
    Guid PaymentRecordId,
    string CustomerReference,
    string Provider,
    Money Amount,
    DateTimeOffset OccurredAt) : IDomainEvent;
