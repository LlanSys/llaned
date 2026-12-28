using LE.Domain.Features.ControlPlane.Billing;
using LE.Domain.Features.ControlPlane.Billing.Enums;
using LE.Domain.Features.ControlPlane.Contracts;

namespace LE.Infrastructure.Features.ControlPlane.Billing;

/// <summary>
/// Scripts and costs added up by workspace and billing day, so any client and period can be priced without another query.
/// Work done before the ledger began is left out, because it is never invoiced.
/// </summary>
internal sealed class BillingUsage(
    IReadOnlyCollection<BillingUsage.DayScripts> scripts,
    IReadOnlyCollection<BillingUsage.DayCost> costs,
    IReadOnlyCollection<BillingUsage.DayUnpriced> unpriced)
{
    private readonly ILookup<Guid, DayScripts> _scripts = scripts.ToLookup(row => row.TenantId);
    private readonly ILookup<Guid, DayCost> _costs = costs.ToLookup(row => row.TenantId);
    private readonly ILookup<Guid, DayUnpriced> _unpriced = unpriced.ToLookup(row => row.TenantId);

    public IEnumerable<Guid> Workspaces => _scripts.Select(group => group.Key).Union(_costs.Select(group => group.Key)).Union(_unpriced.Select(group => group.Key));

    public int Scripts(BillingRange range)
    {
        return _scripts.SelectMany(group => group).Where(row => range.Contains(row.Day)).Sum(row => row.Count);
    }

    public int Scripts(Guid tenantId, BillingRange range)
    {
        return _scripts[tenantId].Where(row => range.Contains(row.Day)).Sum(row => row.Count);
    }

    public IEnumerable<DayCost> Costs(Guid tenantId, BillingRange range)
    {
        return _costs[tenantId].Where(row => range.Contains(row.Day));
    }

    /// <summary>Calls whose model had no price, so their cost is unknown until staff enter it.</summary>
    public int Unpriced(Guid tenantId, BillingRange range)
    {
        return _unpriced[tenantId].Where(row => range.Contains(row.Day)).Sum(row => row.Count);
    }

    public static async Task<BillingUsage> LoadAsync(
        IControlPlaneUnitOfWork work,
        BillingRange range,
        IReadOnlyCollection<Guid>? tenantIds,
        CancellationToken cancellationToken)
    {
        var from = BillingCalendar.StartOf(range.Start);
        var to = BillingCalendar.StartOf(range.End.AddDays(1));
        var all = tenantIds is null;
        var ids = tenantIds ?? [];

        var scripts = await work.BillableUnitEntries.ListAsync(query => query
            .Where(entry => entry.Unit == UsageUnits.ScriptGraded && !entry.IsHistorical && entry.OccurredAt >= from && entry.OccurredAt < to
                && (all || ids.Contains(entry.TenantId)))
            .GroupBy(entry => new { entry.TenantId, Day = TimeZoneInfo.ConvertTimeBySystemTimeZoneId(entry.OccurredAt.UtcDateTime, BillingCalendar.TimeZoneId).Date })
            .Select(group => new { group.Key.TenantId, group.Key.Day, Count = group.Sum(entry => entry.Quantity) }), cancellationToken).ConfigureAwait(false);

        var costs = await work.UsageCostEntries.ListAsync(query => query
            .Where(entry => entry.State != UsageCostState.Started && entry.Cost != null && !entry.IsHistorical && entry.OccurredAt >= from && entry.OccurredAt < to
                && (all || ids.Contains(entry.TenantId)))
            .GroupBy(entry => new
            {
                entry.TenantId,
                Day = TimeZoneInfo.ConvertTimeBySystemTimeZoneId(entry.OccurredAt.UtcDateTime, BillingCalendar.TimeZoneId).Date,
                entry.Currency,
                entry.State
            })
            .Select(group => new { group.Key.TenantId, group.Key.Day, group.Key.Currency, group.Key.State, Cost = group.Sum(entry => entry.Cost) }),
            cancellationToken).ConfigureAwait(false);

        var unpriced = await work.UsageCostEntries.ListAsync(query => query
            .Where(entry => entry.State != UsageCostState.Started && entry.Cost == null && !entry.IsHistorical && entry.OccurredAt >= from && entry.OccurredAt < to
                && (all || ids.Contains(entry.TenantId)) && !query.Any(other => other.CorrectsEntryId == entry.Id))
            .Select(entry => new { entry.TenantId, entry.OccurredAt }), cancellationToken).ConfigureAwait(false);

        return new BillingUsage(
            [.. scripts.Select(row => new DayScripts(row.TenantId, DateOnly.FromDateTime(row.Day), row.Count))],
            [.. costs.Select(row => new DayCost(row.TenantId, DateOnly.FromDateTime(row.Day), row.Currency ?? BillingCurrencies.Usd, row.State == UsageCostState.Unknown, row.Cost ?? 0m))],
            [.. unpriced.GroupBy(row => (row.TenantId, Day: BillingCalendar.DayOf(row.OccurredAt))).Select(group => new DayUnpriced(group.Key.TenantId, group.Key.Day, group.Count()))]);
    }

    internal sealed record DayScripts(Guid TenantId, DateOnly Day, int Count);

    /// <summary>IsEstimate marks calls that never reported back, whose cost is only an estimate.</summary>
    internal sealed record DayCost(Guid TenantId, DateOnly Day, string Currency, bool IsEstimate, decimal Cost);

    internal sealed record DayUnpriced(Guid TenantId, DateOnly Day, int Count);
}
