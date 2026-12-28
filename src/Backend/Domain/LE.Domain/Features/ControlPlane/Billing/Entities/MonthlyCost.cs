using LE.Domain.Features.ControlPlane.Billing.Enums;

namespace LE.Domain.Features.ControlPlane.Billing.Entities;

/// <summary>
/// A monthly figure that staff enter: a shared cost, or a provider's bill named by its provider key. Entering the same
/// month, kind and name again replaces the figure; the earlier row stays as history.
/// </summary>
public sealed class MonthlyCost
{
    public Guid Id { get; init; } = Guid.CreateVersion7();

    /// <summary>The first day of the month.</summary>
    public required DateOnly Month
    {
        get; init => field = new DateOnly(value.Year, value.Month, 1);
    }

    public MonthlyCostKind Kind
    {
        get; init;
    }

    public required string Name
    {
        get; init;
    }

    public decimal Amount
    {
        get; init;
    }

    public required string Currency
    {
        get; init;
    }

    public DateTimeOffset CreatedAt
    {
        get; init;
    }

    public required string CreatedBy
    {
        get; init;
    }

    /// <summary>Keeps only the newest row for each month, kind and name.</summary>
    public static IReadOnlyList<MonthlyCost> Current(IEnumerable<MonthlyCost> rows)
    {
        ArgumentNullException.ThrowIfNull(rows);
        return [.. rows.GroupBy(row => (row.Month, row.Kind)).SelectMany(group => group
            .GroupBy(row => row.Name, StringComparer.OrdinalIgnoreCase)
            .Select(named => named.OrderBy(row => row.CreatedAt).ThenBy(row => row.Id).Last()))];
    }
}
