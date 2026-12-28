namespace LE.Domain.Features.ControlPlane.Billing;

/// <summary>Whole days, including both ends.</summary>
public readonly record struct BillingRange(DateOnly Start, DateOnly End)
{
    public int Days => End.DayNumber - Start.DayNumber + 1;

    public bool Contains(DateOnly day)
    {
        return day >= Start && day <= End;
    }

    public bool Overlaps(BillingRange other)
    {
        return Start <= other.End && other.Start <= End;
    }

    /// <summary>The days in both ranges, or null when there are none.</summary>
    public BillingRange? Intersect(BillingRange other)
    {
        return Overlaps(other)
            ? new BillingRange(Start > other.Start ? Start : other.Start, End < other.End ? End : other.End)
            : null;
    }
}
