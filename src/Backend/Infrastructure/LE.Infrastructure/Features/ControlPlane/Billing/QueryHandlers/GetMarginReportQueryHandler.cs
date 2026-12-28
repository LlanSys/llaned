using LE.Application.Features.ControlPlane.Billing.Queries;
using LE.Domain.Features.ControlPlane.Billing;
using LE.Domain.Features.ControlPlane.Billing.Entities;
using LE.Domain.Features.ControlPlane.Billing.Enums;
using LE.Domain.Features.ControlPlane.Billing.Pricing;
using LE.Domain.Features.ControlPlane.Contracts;
using LE.Infrastructure.Configuration;
using LE.SharedKernel.Dtos.Common;
using LE.SharedKernel.Features.ControlPlane.Billing.Dtos;
using MediatR;
using Microsoft.Extensions.Options;

namespace LE.Infrastructure.Features.ControlPlane.Billing.QueryHandlers;

/// <summary>
/// Compares what clients are charged with what serving them costs, for every billing period that touches a month. The
/// amounts cover the whole period, so a termly client shows the term. Provider bills are compared by UTC month, which is
/// how the providers bill.
/// </summary>
internal sealed class GetMarginReportQueryHandler(IControlPlaneUnitOfWork work, IOptions<BillingSettings> settings, TimeProvider clock)
    : IRequestHandler<GetMarginReportQuery, AppResponse<MarginReportResponse>>
{
    public async Task<AppResponse<MarginReportResponse>> Handle(GetMarginReportQuery request, CancellationToken cancellationToken)
    {
        if (!BillingCurrencies.IsSupported(request.Currency))
        {
            return AppResponses.Failure<MarginReportResponse>("Choose KES or USD.");
        }

        var today = BillingCalendar.DayOf(clock.GetUtcNow());
        var month = BillingCalendar.MonthOf(request.Month ?? today);
        var periods = await work.BillingPeriods.ListAsync(query => query.Where(period => period.StartsOn <= month.End && period.EndsOn >= month.Start), cancellationToken).ConfigureAwait(false);
        var book = await BillingBook.LoadAsync(work, [.. periods.Select(period => period.BillingAccountId).Distinct()], today, cancellationToken).ConfigureAwait(false);

        // Shared costs are divided by calendar month, so usage is needed for every month that a listed period touches.
        var span = new BillingRange(
            BillingCalendar.MonthOf(periods.Select(period => period.StartsOn).Append(month.Start).Min()).Start,
            BillingCalendar.MonthOf(periods.Select(period => period.EndsOn).Append(month.End).Max()).End);

        var usage = await BillingUsage.LoadAsync(work, span, null, cancellationToken).ConfigureAwait(false);
        var entered = await work.MonthlyCosts.ListAsync(query => query.Where(cost => cost.Month >= span.Start && cost.Month <= span.End), cancellationToken).ConfigureAwait(false);
        var monthly = MonthlyCost.Current(entered);
        var shared = new SharedCostShare(monthly, usage, book, request.Currency, today);

        var rows = periods.Select(period => Row(book, book.Price(period, usage), usage, shared, request.Currency)).ToList();
        rows.AddRange(await UnbilledAsync(book, usage, shared, month, request.Currency, cancellationToken).ConfigureAwait(false));

        // The clients that need a look come first: losses, then thin margins, then anything that could not be worked out.
        var ordered = rows.OrderBy(row => row.AccountId is null).ThenBy(row => row.MarginPercent ?? decimal.MaxValue).ThenBy(row => row.Name, StringComparer.Ordinal).ToList();
        var page = ListPaging.Resolve(request.Page, request.PageSize, ordered.Count);
        var (bills, tolerance) = (await BillsAsync(month, monthly, cancellationToken).ConfigureAwait(false), settings.Value.ProviderBillTolerancePercent);
        var problems = shared.Problems(month).ToList();
        var providers = await work.ProviderPrices.ListAsync(query => query.Select(price => price.Provider).Distinct().OrderBy(provider => provider), cancellationToken).ConfigureAwait(false);

        if (book.Rates.Find(BillingCurrencies.Usd, BillingCurrencies.Kes, book.RateDay(month)) is { } rate
            && book.RateDay(month).DayNumber - rate.AsOf.DayNumber > ExchangeRateTable.FreshDays)
        {
            problems.Add($"The newest exchange rate is from {BillingBook.Day(rate.AsOf)}. Add a current one.");
        }

        return AppResponses.Success(new MarginReportResponse(month.Start, request.Currency, [.. ordered.Skip(page.Skip).Take(page.PageSize)], ordered.Count, page.Page, page.PageSize,
            usage.Scripts(month), Rounded(shared.Total(month)), shared.PerScript(month), bills, tolerance,
            [.. monthly.Where(cost => month.Contains(cost.Month)).OrderBy(cost => cost.Kind).ThenBy(cost => cost.Name, StringComparer.Ordinal)
                .Select(cost => new MonthlyCostResponse(cost.Id, cost.Month, cost.Kind.ToString(), cost.Name, cost.Amount, cost.Currency, cost.CreatedAt))], providers, problems));
    }

    private static MarginRowResponse Row(BillingBook book, PricedPeriod priced, BillingUsage usage, SharedCostShare shared, string currency)
    {
        var range = priced.Period.Range;
        var problems = priced.Problems.ToList();
        var workspaces = book.Covered(priced.Account.Id, range).ToList();
        var day = book.RateDay(range);
        var income = priced.Calculation is { } calculation && !(priced.Plan!.Model == PricingModel.CostPlus && calculation.Lines.All(line => line.Kind != InvoiceLineKind.Usage))
            ? book.Rates.Convert(calculation.Net, priced.Account.Currency, currency, day)
            : null;

        if (income is null && priced.Calculation is not null && book.Rates.Convert(1m, priced.Account.Currency, currency, day) is null)
        {
            problems.Add(BillingBook.MissingRate(priced.Account.Currency, currency, day));
        }

        var costs = Costs(book, workspaces, usage, currency, day, problems);
        var share = shared.For(workspaces, problems);
        var margin = income - costs.Total - share;
        var percent = income is { } price && margin is not null ? InvoiceCalculator.MarginPercent(price, price - margin.Value) : null;
        var target = priced.Version?.TargetMarginPercent;

        if (priced.IsRunning)
        {
            problems.Add("The period is still running: the base fee is for all of it, and the costs are to date.");
        }

        return new MarginRowResponse(priced.Account.Id, priced.Account.LegalName, priced.Period.Id, range.Start, range.End, priced.IsRunning,
            workspaces.Sum(workspace => usage.Scripts(workspace.TenantId, workspace.Range)), Rounded(income), Rounded(costs.Total), Rounded(costs.Estimated), Rounded(share), Rounded(margin),
            Rounded(percent), target, margin is not null && (margin < 0 || percent < target), [.. problems.Distinct(StringComparer.Ordinal)]);
    }

    /// <summary>Workspaces with usage in the month on days that no account pays for, such as Demo or a client not set up yet.</summary>
    private async Task<IReadOnlyList<MarginRowResponse>> UnbilledAsync(
        BillingBook book,
        BillingUsage usage,
        SharedCostShare shared,
        BillingRange month,
        string currency,
        CancellationToken cancellationToken)
    {
        var tenantIds = usage.Workspaces.ToList();
        var links = await work.BillingAccountWorkspaces.ListAsync(query => query.Where(link => tenantIds.Contains(link.TenantId)), cancellationToken).ConfigureAwait(false);
        var periods = await work.BillingPeriods.ListAsync(query => query.Where(period => period.StartsOn <= month.End && period.EndsOn >= month.Start), cancellationToken).ConfigureAwait(false);
        var names = (await work.Tenants.ListAsync(query => query.Where(tenant => tenantIds.Contains(tenant.Id)).Select(tenant => new { tenant.Id, tenant.DisplayName }), cancellationToken).ConfigureAwait(false))
            .ToDictionary(tenant => tenant.Id, tenant => tenant.DisplayName);

        var days = Enumerable.Range(0, month.Days).Select(month.Start.AddDays).ToList();
        var rows = new List<MarginRowResponse>();

        foreach (var tenantId in tenantIds)
        {
            var paid = links.Where(link => link.TenantId == tenantId)
                .SelectMany(link => periods.Where(period => period.BillingAccountId == link.BillingAccountId).Select(period => period.Range.Intersect(link.Range)))
                .OfType<BillingRange>().ToList();

            var unpaid = days.Where(day => !paid.Exists(range => range.Contains(day))).Select(day => (tenantId, new BillingRange(day, day))).ToList();
            var problems = new List<string>();
            var costs = Costs(book, unpaid, usage, currency, book.RateDay(month), problems);
            var scripts = unpaid.Sum(item => usage.Scripts(tenantId, item.Item2));

            if (scripts == 0 && costs.Total == 0 && problems.Count == 0)
            {
                continue;
            }

            var share = shared.For(unpaid, problems);
            rows.Add(new MarginRowResponse(null, names.GetValueOrDefault(tenantId, "Unknown workspace"), null, month.Start, month.End, false, scripts, null, Rounded(costs.Total), Rounded(costs.Estimated),
                Rounded(share), Rounded(-(costs.Total + share)), null, null, false, [.. problems.Prepend("Nobody is charged for this usage.").Distinct(StringComparer.Ordinal)]));
        }

        return rows;
    }

    private static (decimal? Total, decimal? Estimated) Costs(
        BillingBook book,
        IReadOnlyCollection<(Guid TenantId, BillingRange Range)> workspaces,
        BillingUsage usage,
        string currency,
        DateOnly day,
        List<string> problems)
    {
        var unpriced = workspaces.Sum(workspace => usage.Unpriced(workspace.TenantId, workspace.Range));

        if (unpriced > 0)
        {
            problems.Add($"{unpriced} paid {(unpriced == 1 ? "call has" : "calls have")} no price, so the real cost is higher.");
        }

        decimal total = 0m, estimated = 0m;

        foreach (var group in workspaces.SelectMany(workspace => usage.Costs(workspace.TenantId, workspace.Range)).GroupBy(row => (row.Currency, row.IsEstimate)))
        {
            if (book.Rates.Convert(group.Sum(row => row.Cost), group.Key.Currency, currency, day) is not { } converted)
            {
                problems.Add(BillingBook.MissingRate(group.Key.Currency, currency, day));
                return (null, null);
            }

            total += converted;
            estimated += group.Key.IsEstimate ? converted : 0m;
        }

        return (total, estimated);
    }

    private async Task<IReadOnlyList<ProviderBillCheckResponse>> BillsAsync(BillingRange month, IReadOnlyList<MonthlyCost> monthly, CancellationToken cancellationToken)
    {
        var from = new DateTimeOffset(month.Start.ToDateTime(TimeOnly.MinValue), TimeSpan.Zero);
        var to = from.AddMonths(1);
        var ledger = await work.UsageCostEntries.ListAsync(query => query
            .Where(entry => entry.State != UsageCostState.Started && entry.Cost != null && entry.OccurredAt >= from && entry.OccurredAt < to)
            .GroupBy(entry => new { entry.Provider, entry.Currency })
            .Select(group => new { group.Key.Provider, group.Key.Currency, Cost = group.Sum(entry => entry.Cost) }), cancellationToken).ConfigureAwait(false);

        var bills = monthly.Where(cost => cost.Kind == MonthlyCostKind.ProviderBill && month.Contains(cost.Month)).ToDictionary(cost => cost.Name, StringComparer.Ordinal);
        var tolerance = settings.Value.ProviderBillTolerancePercent;
        var recorded = ledger.Select(row => (row.Provider, Currency: row.Currency ?? BillingCurrencies.Usd, Cost: row.Cost ?? 0m)).ToList();
        recorded.AddRange(bills.Values.Where(bill => recorded.TrueForAll(row => !string.Equals(row.Provider, bill.Name, StringComparison.Ordinal))).Select(bill => (bill.Name, bill.Currency, 0m)));

        return
        [
            .. recorded.OrderBy(row => row.Provider, StringComparer.Ordinal).Select(row =>
            {
                var bill = bills.GetValueOrDefault(row.Provider);
                var comparable = bill is not null && string.Equals(bill.Currency, row.Currency, StringComparison.Ordinal);
                decimal? difference = !comparable ? null : bill!.Amount == row.Cost ? 0m : bill.Amount == 0 ? 100m : (row.Cost - bill.Amount) / bill.Amount * 100m;
                return new ProviderBillCheckResponse(row.Provider, row.Currency, BillingCurrencies.Round(row.Cost), bill?.Amount, bill?.Currency, Rounded(difference),
                    bill is not null && (!comparable || Math.Abs(difference!.Value) > tolerance));
            })
        ];
    }

    private static decimal? Rounded(decimal? amount)
    {
        return amount is { } value ? BillingCurrencies.Round(value) : null;
    }

    /// <summary>Divides each month's shared costs by the scripts graded in it, for all clients together.</summary>
    private sealed class SharedCostShare(IReadOnlyList<MonthlyCost> costs, BillingUsage usage, BillingBook book, string currency, DateOnly today)
    {
        private readonly Dictionary<DateOnly, (decimal? Total, decimal? PerScript)> _months = [];

        public decimal? Total(BillingRange month)
        {
            return Month(month).Total;
        }

        public decimal? PerScript(BillingRange month)
        {
            return Month(month).PerScript;
        }

        public decimal? For(IReadOnlyCollection<(Guid TenantId, BillingRange Range)> workspaces, List<string> problems)
        {
            var share = 0m;

            foreach (var group in workspaces.SelectMany(workspace => BillingCalendar.MonthsIn(workspace.Range)
                .Where(month => month.Start <= today)
                .Select(month => (Month: month, Scripts: usage.Scripts(workspace.TenantId, workspace.Range.Intersect(month)!.Value)))).GroupBy(item => item.Month))
            {
                var scripts = group.Sum(item => item.Scripts);

                if (scripts == 0)
                {
                    continue;
                }

                if (!HasFigures(group.Key))
                {
                    problems.Add($"No shared costs are entered for {Name(group.Key)}.");
                }
                else if (Month(group.Key).PerScript is { } price)
                {
                    share += scripts * price;
                }
                else
                {
                    problems.Add(BillingBook.MissingRate(BillingCurrencies.Usd, BillingCurrencies.Kes, book.RateDay(group.Key)));
                    return null;
                }
            }

            return share;
        }

        public IEnumerable<string> Problems(BillingRange month)
        {
            if (!HasFigures(month))
            {
                yield return $"No shared costs are entered for {Name(month)}.";
            }
            else if (usage.Scripts(month) <= 0)
            {
                yield return "No scripts were graded in this month, so its shared costs are not divided between clients.";
            }
        }

        private bool HasFigures(BillingRange month)
        {
            return costs.Any(cost => cost.Kind == MonthlyCostKind.Shared && cost.Month == month.Start);
        }

        private (decimal? Total, decimal? PerScript) Month(BillingRange month)
        {
            if (_months.TryGetValue(month.Start, out var known))
            {
                return known;
            }

            decimal? total = 0m;

            foreach (var cost in costs.Where(cost => cost.Kind == MonthlyCostKind.Shared && cost.Month == month.Start))
            {
                total += book.Rates.Convert(cost.Amount, cost.Currency, currency, book.RateDay(month));
            }

            var scripts = usage.Scripts(month);
            return _months[month.Start] = (total, scripts > 0 ? total / scripts : null);
        }

        private static string Name(BillingRange month)
        {
            return month.Start.ToString("MMMM yyyy", System.Globalization.CultureInfo.InvariantCulture);
        }
    }
}
