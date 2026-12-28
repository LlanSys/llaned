namespace LE.Domain.Features.ControlPlane.Billing.Entities;

/// <summary>
/// One unit a client is charged for. A workspace, unit and source occur once, so a script graded again is not charged
/// again. Entries are only ever added: a script that must not be charged gets a second entry that takes it away.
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

    /// <summary>One for a counted script; the opposite of the original for a reversal.</summary>
    public int Quantity
    {
        get; init;
    } = 1;

    /// <summary>The entry that this one takes away.</summary>
    public Guid? ReversesEntryId
    {
        get; init;
    }

    /// <summary>Takes this entry away. Reversing the reversal charges the script again.</summary>
    public BillableUnitEntry Reverse(DateTimeOffset now)
    {
        return new BillableUnitEntry
        {
            TenantId = TenantId,
            Unit = Unit,
            SourceId = SourceId,
            OccurredAt = OccurredAt,
            RecordedAt = now,
            IsHistorical = IsHistorical,
            Quantity = -Quantity,
            ReversesEntryId = Id
        };
    }
}
