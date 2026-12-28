using LE.Domain.Features.ControlPlane.Billing.Enums;

namespace LE.Domain.Features.ControlPlane.Billing.Entities;

/// <summary>The days that one invoice covers. An account's periods never overlap.</summary>
public sealed class BillingPeriod
{
    public Guid Id { get; init; } = Guid.CreateVersion7();

    public required Guid BillingAccountId
    {
        get; init;
    }

    public required DateOnly StartsOn
    {
        get; set;
    }

    public required DateOnly EndsOn
    {
        get; set;
    }

    public BillingPeriodState State
    {
        get; private set;
    } = BillingPeriodState.Open;

    public BillingRange Range => new(StartsOn, EndsOn);
}
