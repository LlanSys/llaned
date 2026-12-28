namespace LE.Domain.Features.ControlPlane.Billing.Entities;

/// <summary>Who changed billing data, when, what and why. Rows are only ever added.</summary>
public sealed class BillingChange
{
    public Guid Id { get; init; } = Guid.CreateVersion7();

    /// <summary>The account the change belongs to, or null for prices and rates that every client shares.</summary>
    public Guid? BillingAccountId
    {
        get; init;
    }

    public required string Summary
    {
        get; init;
    }

    public required string Reason
    {
        get; init;
    }

    /// <summary>Mentions a cost, markup or margin, so only staff who may see those can read it.</summary>
    public bool ShowsCosts
    {
        get; init;
    }

    public DateTimeOffset ChangedAt
    {
        get; init;
    }

    public required string ChangedBy
    {
        get; init;
    }

    /// <summary>The person's name when the change was made.</summary>
    public required string ChangedByName
    {
        get; init;
    }
}
