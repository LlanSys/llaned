using LE.Domain.Features.ControlPlane.Billing.Enums;

namespace LE.Domain.Features.ControlPlane.Billing.Entities;

/// <summary>
/// An invoice for one billing period, or the credit note that takes one back. A draft can be calculated again; from the
/// moment it is issued only its state changes, and the database refuses anything else.
/// </summary>
public sealed class Invoice
{
    private readonly List<InvoiceItem> _items = [];

    private Invoice()
    {
    }

    public Guid Id { get; private set; } = Guid.CreateVersion7();

    public InvoiceKind Kind
    {
        get; private set;
    }

    public InvoiceState State
    {
        get; private set;
    }

    public Guid BillingAccountId
    {
        get; private set;
    }

    public Guid BillingPeriodId
    {
        get; private set;
    }

    public DateOnly StartsOn
    {
        get; private set;
    }

    public DateOnly EndsOn
    {
        get; private set;
    }

    public string Currency { get; private set; } = string.Empty;

    /// <summary>Null until it is issued.</summary>
    public string? Number
    {
        get; private set;
    }

    /// <summary>The reference from eTIMS or the accounting system, when the tax provider needs one.</summary>
    public string? TaxReference
    {
        get; private set;
    }

    /// <summary>For a credit note, the invoice it takes back.</summary>
    public Guid? CreditsInvoiceId
    {
        get; private set;
    }

    public string ClientName { get; private set; } = string.Empty;

    public string? ClientTaxPin
    {
        get; private set;
    }

    public List<string> Workspaces { get; private set; } = [];

    public string? PlanName
    {
        get; private set;
    }

    /// <summary>Scripts counted when it was calculated. Later ones are charged as an adjustment.</summary>
    public int Scripts
    {
        get; private set;
    }

    /// <summary>The exchange rate that priced its usage, kept so an adjustment uses the same one. Null when none was needed.</summary>
    public Guid? ExchangeRateId
    {
        get; private set;
    }

    public bool IsComplete
    {
        get; private set;
    }

    public List<string> HoldReasons { get; private set; } = [];

    public decimal Net
    {
        get; private set;
    }

    public decimal Tax
    {
        get; private set;
    }

    public decimal Total
    {
        get; private set;
    }

    public DateTimeOffset CreatedAt
    {
        get; private set;
    }

    /// <summary>When the figures were last calculated. It also gives every recalculated draft a new version, so nobody approves lines they did not see.</summary>
    public DateTimeOffset CalculatedAt
    {
        get; private set;
    }

    public DateTimeOffset? ApprovedAt
    {
        get; private set;
    }

    public DateTimeOffset? IssuedAt
    {
        get; private set;
    }

    public DateOnly? IssuedOn
    {
        get; private set;
    }

    public DateOnly? DueOn
    {
        get; private set;
    }

    public byte[] RowVersion { get; private set; } = [];

    public IReadOnlyList<InvoiceItem> Items => _items;

    /// <summary>Why it cannot be approved, or null.</summary>
    public string? ApprovalProblem => State != InvoiceState.Draft ? "Only a draft can be approved."
        : !IsComplete ? "Something the price needs is missing. Put it right, then calculate the draft again."
        : Total < 0 ? "The total is below zero, so it cannot be an invoice. Discard it; the adjustments go on the next one."
        : null;

    public static Invoice Create(BillingPeriod period, string currency, InvoiceDraft draft, DateTimeOffset now)
    {
        ArgumentNullException.ThrowIfNull(period);

        var invoice = new Invoice
        {
            Kind = InvoiceKind.Invoice,
            State = InvoiceState.Draft,
            BillingAccountId = period.BillingAccountId,
            BillingPeriodId = period.Id,
            StartsOn = period.StartsOn,
            EndsOn = period.EndsOn,
            Currency = currency,
            CreatedAt = now,
            CalculatedAt = now
        };

        invoice.Fill(draft);
        return invoice;
    }

    public void Recalculate(InvoiceDraft draft, DateTimeOffset now)
    {
        Require(InvoiceState.Draft);
        CalculatedAt = now;
        Fill(draft);
    }

    public void Approve(DateTimeOffset now)
    {
        if (ApprovalProblem is { } problem)
        {
            throw new InvalidOperationException(problem);
        }

        State = InvoiceState.Approved;
        ApprovedAt = now;
    }

    /// <summary>Allowed until it has a number, because the client has not seen it.</summary>
    public void Discard()
    {
        Require(InvoiceState.Draft, InvoiceState.Approved);
        State = InvoiceState.Discarded;
    }

    public void Issue(string number, string? taxReference, InvoiceClient client, DateOnly today, int paymentDays, DateTimeOffset now)
    {
        Require(InvoiceState.Approved);
        Address(client);
        Stamp(number, taxReference, today, now);
        DueOn = today.AddDays(paymentDays);
    }

    /// <summary>Takes the whole invoice back with an issued credit note.</summary>
    public Invoice Credit(string number, string? taxReference, DateOnly today, DateTimeOffset now)
    {
        if (Kind != InvoiceKind.Invoice)
        {
            throw new InvalidOperationException("A credit note cannot be credited.");
        }

        Require(InvoiceState.Issued);

        var note = new Invoice
        {
            Kind = InvoiceKind.CreditNote,
            BillingAccountId = BillingAccountId,
            BillingPeriodId = BillingPeriodId,
            StartsOn = StartsOn,
            EndsOn = EndsOn,
            Currency = Currency,
            CreditsInvoiceId = Id,
            CreatedAt = now,
            CalculatedAt = now
        };

        note.Fill(new InvoiceDraft(new InvoiceClient(ClientName, ClientTaxPin, Workspaces), PlanName, Scripts, ExchangeRateId, true, [], [.. _items.Select(item => item.Negate())]));
        note.Stamp(number, taxReference, today, now);
        State = InvoiceState.Credited;
        return note;
    }

    private void Stamp(string number, string? taxReference, DateOnly today, DateTimeOffset now)
    {
        Number = number;
        TaxReference = taxReference;
        IssuedOn = today;
        IssuedAt = now;
        State = InvoiceState.Issued;
    }

    private void Fill(InvoiceDraft draft)
    {
        ArgumentNullException.ThrowIfNull(draft);
        Address(draft.Client);
        PlanName = draft.PlanName;
        Scripts = draft.Scripts;
        ExchangeRateId = draft.ExchangeRateId;
        IsComplete = draft.IsComplete;
        HoldReasons = [.. draft.HoldReasons];
        _items.Clear();
        _items.AddRange(draft.Items);
        Tax = _items.Where(item => item.Kind == InvoiceLineKind.Tax).Sum(item => item.Amount);
        Total = _items.Sum(item => item.Amount);
        Net = Total - Tax;
    }

    private void Address(InvoiceClient client)
    {
        ArgumentNullException.ThrowIfNull(client);
        ClientName = client.Name;
        ClientTaxPin = client.TaxPin;
        Workspaces = [.. client.Workspaces];
    }

    private void Require(params InvoiceState[] states)
    {
        if (!states.Contains(State))
        {
            throw new InvalidOperationException($"This is not possible for an invoice that is {State}.");
        }
    }
}
