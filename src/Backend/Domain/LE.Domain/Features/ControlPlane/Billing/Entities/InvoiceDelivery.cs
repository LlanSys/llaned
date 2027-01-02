using LE.Domain.Features.ControlPlane.Billing.Enums;

namespace LE.Domain.Features.ControlPlane.Billing.Entities;

/// <summary>
/// One invoice or statement to one address, retried until it is sent. It is separate from issuing, so a failed email never makes a second
/// invoice. The lease is saved before the email leaves, so two hosts do not send it together.
/// </summary>
public sealed class InvoiceDelivery
{
    private static readonly TimeSpan Lease = TimeSpan.FromMinutes(10);

    private static readonly TimeSpan[] Waits =
    [
        TimeSpan.FromMinutes(1),
        TimeSpan.FromMinutes(5),
        TimeSpan.FromMinutes(30),
        TimeSpan.FromHours(2),
        TimeSpan.FromHours(6),
        TimeSpan.FromHours(24)
    ];

    private InvoiceDelivery()
    {
    }

    public static int MaxAttempts => Waits.Length + 1;

    public Guid Id { get; private set; } = Guid.CreateVersion7();

    /// <summary>The invoice it carries, or null when it carries a statement.</summary>
    public Guid? InvoiceId
    {
        get; private set;
    }

    public Guid? StatementId
    {
        get; private set;
    }

    public string Recipient { get; private set; } = string.Empty;

    public InvoiceDeliveryState State
    {
        get; private set;
    }

    public int Attempts
    {
        get; private set;
    }

    /// <summary>When it may next be tried. While an attempt runs, this is when its lease ends.</summary>
    public DateTimeOffset NextAttemptAt
    {
        get; private set;
    }

    public DateTimeOffset CreatedAt
    {
        get; private set;
    }

    public DateTimeOffset? SentAt
    {
        get; private set;
    }

    public static InvoiceDelivery Create(Guid invoiceId, string recipient, DateTimeOffset now)
    {
        return new InvoiceDelivery { InvoiceId = invoiceId, Recipient = recipient, State = InvoiceDeliveryState.Pending, CreatedAt = now, NextAttemptAt = now };
    }

    public static InvoiceDelivery ForStatement(Guid statementId, string recipient, DateTimeOffset now)
    {
        return new InvoiceDelivery { StatementId = statementId, Recipient = recipient, State = InvoiceDeliveryState.Pending, CreatedAt = now, NextAttemptAt = now };
    }

    public bool TryStart(DateTimeOffset now)
    {
        if (State != InvoiceDeliveryState.Pending || NextAttemptAt > now)
        {
            return false;
        }

        Attempts++;
        NextAttemptAt = now + Lease;
        return true;
    }

    public void Report(bool sent, DateTimeOffset now)
    {
        if (sent)
        {
            State = InvoiceDeliveryState.Sent;
            SentAt = now;
        }
        else if (Attempts >= MaxAttempts)
        {
            State = InvoiceDeliveryState.Failed;
        }
        else
        {
            NextAttemptAt = now + Waits[Attempts - 1];
        }
    }
}
