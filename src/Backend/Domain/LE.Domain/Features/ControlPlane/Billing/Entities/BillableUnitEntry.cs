namespace LE.Domain.Features.ControlPlane.Billing.Entities;

/// <summary>
/// One unit a client is charged for. A workspace, unit and source occur once, so a script graded again is not charged
/// again. Entries are only ever added.
/// </summary>
public sealed class BillableUnitEntry
{
    public Guid Id { get; init; } = Guid.CreateVersion7();

    public required Guid TenantId
    {
        get; init;
    }

    public required string Unit
    {
        get; init;
    }

    /// <summary>The script, for <see cref="UsageUnits.ScriptGraded"/>.</summary>
    public required Guid SourceId
    {
        get; init;
    }

    public DateTimeOffset OccurredAt
    {
        get; init;
    }

    public DateTimeOffset RecordedAt
    {
        get; init;
    }

    /// <summary>Graded before the ledger existed. Counted for information and never invoiced.</summary>
    public bool IsHistorical
    {
        get; init;
    }
}
