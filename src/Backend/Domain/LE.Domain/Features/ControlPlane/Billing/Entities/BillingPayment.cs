using LE.Domain.Features.ControlPlane.Billing.Enums;

namespace LE.Domain.Features.ControlPlane.Billing.Entities;

/// <summary>
/// Money received from a client, or tax it withheld. It is never edited or deleted: a wrong entry is taken back by a second
/// one with the opposite amount, and then the right one can be recorded with the same reference.
/// </summary>
public sealed class BillingPayment
{
    private BillingPayment()
    {
    }

    public Guid Id { get; private set; } = Guid.CreateVersion7();

    public Guid BillingAccountId
    {
        get; private set;
    }

    public PaymentMethod Method
    {
        get; private set;
    }

    /// <summary>The bank's, M-Pesa's or certificate's reference, as staff typed it.</summary>
    public string Reference { get; private set; } = string.Empty;

    /// <summary>The reference without spaces and in lowercase, to find a payment that was recorded before.</summary>
    public string ReferenceKey { get; private set; } = string.Empty;

    /// <summary>Negative for an entry that takes another one back.</summary>
    public decimal Amount
    {
        get; private set;
    }

    public string Currency { get; private set; } = string.Empty;

    public DateOnly ReceivedOn
    {
        get; private set;
    }

    public Guid? ReversesPaymentId
    {
        get; private set;
    }

    /// <summary>When another entry took this one back. The only thing that changes on a saved payment.</summary>
    public DateTimeOffset? ReversedAt
    {
        get; private set;
    }

    /// <summary>Why it was taken back, on the entry that does so.</summary>
    public string? Reason
    {
        get; private set;
    }

    public DateTimeOffset CreatedAt
    {
        get; private set;
    }

    public string CreatedBy { get; private set; } = string.Empty;

    public static BillingPayment Record(BillingAccount account, PaymentMethod method, string reference, decimal amount, DateOnly receivedOn, string actor, DateTimeOffset now)
    {
        ArgumentNullException.ThrowIfNull(account);
        ArgumentNullException.ThrowIfNull(reference);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(amount);

        return new BillingPayment
        {
            BillingAccountId = account.Id,
            Method = method,
            Reference = reference.Trim(),
            ReferenceKey = KeyOf(reference),
            Amount = amount,
            Currency = account.Currency,
            ReceivedOn = receivedOn,
            CreatedAt = now,
            CreatedBy = actor
        };
    }

    public BillingPayment Reverse(string reason, DateOnly today, string actor, DateTimeOffset now)
    {
        ArgumentNullException.ThrowIfNull(reason);

        if (ReversesPaymentId is not null || ReversedAt is not null)
        {
            throw new InvalidOperationException("Only a payment that still counts can be reversed.");
        }

        ReversedAt = now;

        return new BillingPayment
        {
            BillingAccountId = BillingAccountId,
            Method = Method,
            Reference = Reference,
            ReferenceKey = ReferenceKey,
            Amount = -Amount,
            Currency = Currency,
            ReceivedOn = today,
            ReversesPaymentId = Id,
            Reason = reason.Trim(),
            CreatedAt = now,
            CreatedBy = actor
        };
    }

    public static string KeyOf(string reference)
    {
        ArgumentNullException.ThrowIfNull(reference);
        return string.Concat(reference.Where(letter => !char.IsWhiteSpace(letter))).ToLowerInvariant();
    }
}
