using LE.Domain.Shared.Contracts.Common;
using LE.Domain.Shared.ValueObjects;
using MediatR;

namespace LE.Domain.Features.Shared.Payments.Events;

public sealed record PaymentFailedEvent(
    Guid PaymentRecordId,
    string CustomerReference,
    string Provider,
    Money Amount,
    string FailureReason,
    DateTimeOffset OccurredAt) : IDomainEvent;
