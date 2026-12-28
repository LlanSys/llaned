using LE.Domain.Features.ControlPlane.Billing.Enums;
using LE.Domain.Shared.Contracts.Common;

namespace LE.Domain.Features.ControlPlane.Billing.Entities;

/// <summary>Who pays. An account can pay for several workspaces, and its details are what an invoice is addressed to.</summary>
public sealed class BillingAccount : IAuditable
{
    public Guid Id { get; init; } = Guid.CreateVersion7();

    public required string LegalName
    {
        get; set;
    }

    public string? TaxPin
    {
        get; set;
    }

    public List<string> BillingEmails
    {
        get; set;
    } = [];

    /// <summary>Fixed, with <see cref="PeriodKind"/>, once the account has a plan: a plan is priced in one currency for one kind of period.</summary>
    public required string Currency
    {
        get; set;
    }

    public BillingPeriodKind PeriodKind
    {
        get; set;
    }

    /// <summary>Days from the invoice date until payment is due.</summary>
    public int PaymentDays
    {
        get; set;
    }

    public bool AutomaticSending
    {
        get; set;
    }

    /// <summary>The last day of the contract, or null while it continues.</summary>
    public DateOnly? EndsOn
    {
        get; set;
    }

    public DateTimeOffset CreatedAt
    {
        get; set;
    }

    public string CreatedBy { get; set; } = string.Empty;

    /// <summary>Also moves when the account's workspaces, plans or terms change, so two people changing them at once cannot both succeed.</summary>
    public DateTimeOffset? UpdatedAt
    {
        get; set;
    }

    public string? UpdatedBy
    {
        get; set;
    }

    public byte[] RowVersion { get; set; } = [];
}
