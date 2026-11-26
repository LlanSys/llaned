using LE.Domain.Shared.Contracts.Common;
using LE.Domain.Shared.ValueObjects;

namespace LE.Domain.Features.Shared.Payments.Events;

public sealed record PaymentCancelledEvent(
    Guid PaymentRecordId,
    string CustomerReference,
    string Provider,
    Money Amount,
    string Reason,
    DateTimeOffset OccurredAt) : IDomainEvent;
