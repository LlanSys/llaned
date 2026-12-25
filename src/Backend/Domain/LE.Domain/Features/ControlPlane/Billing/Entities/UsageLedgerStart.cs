namespace LE.Domain.Features.ControlPlane.Billing.Entities;

/// <summary>The one row saying when counting began, written by the migration that creates the ledger. Scripts graded before then are historical and never invoiced.</summary>
public sealed class UsageLedgerStart
{
    public static readonly Guid SingletonId = Guid.Parse("0194f700-0000-7000-8000-000000000101");

    public Guid Id { get; init; } = SingletonId;

    public DateTimeOffset StartedAt
    {
        get; init;
    }
}
