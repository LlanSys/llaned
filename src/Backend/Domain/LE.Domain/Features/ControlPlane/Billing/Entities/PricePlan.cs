using LE.Domain.Features.ControlPlane.Billing.Enums;

namespace LE.Domain.Features.ControlPlane.Billing.Entities;

/// <summary>A named way of charging. The amounts are in its versions.</summary>
public sealed class PricePlan
{
    public Guid Id { get; init; } = Guid.CreateVersion7();

    public required string Name
    {
        get; init;
    }

    public required string Currency
    {
        get; init;
    }

    public BillingPeriodKind PeriodKind
    {
        get; init;
    }

    public PricingModel Model
    {
        get; init;
    }

    /// <summary>A retired plan cannot be given to another client. Clients already on it stay on it.</summary>
    public bool IsRetired
    {
        get; set;
    }

    public DateTimeOffset CreatedAt
    {
        get; init;
    }
}
