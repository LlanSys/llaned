namespace LE.Domain.Features.ControlPlane.Billing.Entities;

/// <summary>A workspace that an account pays for, on whole days. A workspace has one paying account at a time.</summary>
public sealed class BillingAccountWorkspace
{
    public Guid Id { get; init; } = Guid.CreateVersion7();

    public required Guid BillingAccountId
    {
        get; init;
    }

    public required Guid TenantId
    {
        get; init;
    }

    public required DateOnly StartsOn
    {
        get; init;
    }

    /// <summary>The last day paid for, or null while it continues.</summary>
    public DateOnly? EndsOn
    {
        get; set;
    }

    public BillingRange Range => new(StartsOn, EndsOn ?? DateOnly.MaxValue);
}
