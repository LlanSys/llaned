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

    /// <summary>Its invoice was discarded or credited, so the next one is made only when staff ask for it.</summary>
    public bool WaitsForStaff
    {
        get; private set;
    }

    public BillingRange Range => new(StartsOn, EndsOn);

    /// <summary>A draft invoice was made for it.</summary>
    public void Close()
    {
        Move(BillingPeriodState.Open, BillingPeriodState.Closing);
        WaitsForStaff = false;
    }

    /// <summary>Its invoice was issued.</summary>
    public void Finish()
    {
        Move(BillingPeriodState.Closing, BillingPeriodState.Closed);
    }

    /// <summary>Its invoice was discarded or credited, so the plan and workspaces may change again.</summary>
    public void Reopen()
    {
        State = BillingPeriodState.Open;
        WaitsForStaff = true;
    }

    private void Move(BillingPeriodState from, BillingPeriodState to)
    {
        State = State == from ? to : throw new InvalidOperationException($"A billing period cannot go from {State} to {to}.");
    }
}
