using System.Globalization;
using LE.Domain.Features.ControlPlane.Billing;
using LE.Domain.Features.ControlPlane.Billing.Entities;
using LE.Domain.Features.ControlPlane.Billing.Enums;
using LE.Domain.Features.ControlPlane.Billing.Pricing;
using LE.Domain.Features.ControlPlane.Contracts;

namespace LE.Infrastructure.Features.ControlPlane.Billing;

/// <summary>
/// The accounts, plans and rates needed to price some periods, loaded once. The arithmetic itself is in
/// <see cref="InvoiceCalculator"/>; this only chooses what goes into it.
/// </summary>
internal sealed class BillingBook
{
    private readonly ILookup<Guid, AccountPlan> _plans;
    private readonly Dictionary<Guid, PricePlanVersion> _versions;
    private readonly Dictionary<Guid, PricePlan> _pricePlans;
    private readonly IReadOnlyList<TaxRate> _taxes;
    private readonly DateOnly _today;

    private BillingBook(
        IEnumerable<BillingAccount> accounts,
        IEnumerable<BillingAccountWorkspace> links,
        IEnumerable<AccountPlan> plans,
        IEnumerable<PricePlanVersion> versions,
        IEnumerable<PricePlan> pricePlans,
        IReadOnlyList<TaxRate> taxes,
        ExchangeRateTable rates,
        DateOnly today)
    {
        Accounts = accounts.ToDictionary(account => account.Id);
        Links = links.ToLookup(link => link.BillingAccountId);
        _plans = plans.ToLookup(plan => plan.BillingAccountId);
        _versions = versions.ToDictionary(version => version.Id);
        _pricePlans = pricePlans.ToDictionary(plan => plan.Id);
        _taxes = taxes;
        Rates = rates;
        _today = today;
    }

    public IReadOnlyDictionary<Guid, BillingAccount> Accounts
    {
        get;
    }

    public ILookup<Guid, BillingAccountWorkspace> Links
    {
        get;
    }

    public ExchangeRateTable Rates
    {
        get;
    }

    public static async Task<BillingBook> LoadAsync(
        IControlPlaneUnitOfWork work,
        IReadOnlyCollection<Guid> accountIds,
        DateOnly today,
        CancellationToken cancellationToken)
    {
        var accounts = await work.BillingAccounts.ListAsync(query => query.Where(account => accountIds.Contains(account.Id)), cancellationToken).ConfigureAwait(false);
        var links = await work.BillingAccountWorkspaces.ListAsync(query => query.Where(link => accountIds.Contains(link.BillingAccountId)), cancellationToken).ConfigureAwait(false);
        var plans = await work.AccountPlans.ListAsync(query => query.Where(plan => accountIds.Contains(plan.BillingAccountId)), cancellationToken).ConfigureAwait(false);
        var versionIds = plans.Select(plan => plan.PricePlanVersionId).Distinct().ToList();
        var versions = await work.PricePlanVersions.ListAsync(query => query.Where(version => versionIds.Contains(version.Id)), cancellationToken).ConfigureAwait(false);
        var planIds = versions.Select(version => version.PricePlanId).Distinct().ToList();
        var pricePlans = await work.PricePlans.ListAsync(query => query.Where(plan => planIds.Contains(plan.Id)), cancellationToken).ConfigureAwait(false);
        var taxes = await work.TaxRates.ListAsync(ct: cancellationToken).ConfigureAwait(false);
        var rates = await work.ExchangeRates.ListAsync(ct: cancellationToken).ConfigureAwait(false);
        return new BillingBook(accounts, links, plans, versions, pricePlans, taxes, new ExchangeRateTable(rates), today);
    }

    /// <summary>The day whose tax and exchange rates apply: the period's last day, or today while it is still running.</summary>
    public DateOnly RateDay(BillingRange period)
    {
        return period.End < _today ? period.End : _today;
    }

    /// <summary>
    /// Prices a period. An invoiced one passes the exchange rate its invoice used, because rates entered later must not change it.
    /// </summary>
    public PricedPeriod Price(BillingPeriod period, BillingUsage usage, ExchangeRate? fixedRate = null)
    {
        var rates = fixedRate is null ? Rates : new ExchangeRateTable([fixedRate]);
        var account = Accounts[period.BillingAccountId];
        var assigned = AccountPlan.For(_plans[account.Id], period.Range);
        var running = period.EndsOn >= _today;

        if (assigned is null)
        {
            return new PricedPeriod(account, period, null, null, null, 0, 0, running, null, false, ["The client has no price plan for this period."]);
        }

        var version = _versions[assigned.PricePlanVersionId];
        var plan = _pricePlans[version.PricePlanId];
        var problems = new List<string>();
        var contract = new BillingRange(assigned.StartsOn, account.EndsOn ?? DateOnly.MaxValue);
        var active = contract.End >= contract.Start ? period.Range.Intersect(contract) : null;

        if (active is null)
        {
            return new PricedPeriod(account, period, plan, version, null, 0, 0, running, null, false, ["The contract does not cover this period, so nothing is charged."]);
        }

        var day = RateDay(period.Range);
        var workspaces = Covered(account.Id, active.Value).ToList();

        if (workspaces.Count == 0)
        {
            problems.Add("The account pays for no workspace in this period.");
        }

        decimal? cost = plan.Model == PricingModel.CostPlus ? SettledCost(account.Currency, workspaces, usage, day, rates, problems) : null;
        var tax = version.TaxCode is null ? null : TaxRate.For(_taxes, version.TaxCode, day);

        if (tax is null)
        {
            problems.Add(version.TaxCode is null ? "The price plan has no tax code yet, so no tax is added." : $"Tax code {version.TaxCode} has no rate on {Day(day)}.");
        }

        var scripts = workspaces.Sum(workspace => usage.Scripts(workspace.TenantId, workspace.Range));
        var input = new InvoiceInput(version.TermsFor(plan.Model), period.Range.Days, active.Value.Days, scripts, assigned.DiscountPercent, cost, tax?.Percent);
        var foreign = string.Equals(account.Currency, BillingCurrencies.Usd, StringComparison.Ordinal) ? BillingCurrencies.Kes : BillingCurrencies.Usd;
        var rate = plan.Model == PricingModel.CostPlus ? rates.Find(foreign, account.Currency, day) : null;
        var isComplete = tax is not null && (plan.Model != PricingModel.CostPlus || cost is not null);

        return new PricedPeriod(account, period, plan, version, InvoiceCalculator.Calculate(input), active.Value.Days, scripts, running, rate, isComplete, problems)
        {
            Input = input,
            TaxName = tax?.Name
        };
    }

    /// <summary>The workspaces an account pays for within some days, each with the days it was paid for.</summary>
    public IEnumerable<(Guid TenantId, BillingRange Range)> Covered(Guid accountId, BillingRange days)
    {
        return Links[accountId]
            .Select(link => (link.TenantId, Range: days.Intersect(link.Range)))
            .Where(item => item.Range is not null)
            .Select(item => (item.TenantId, item.Range!.Value));
    }

    /// <summary>Null when a rate is missing. Estimates and unpriced calls are never charged, but they are pointed out.</summary>
    private decimal? SettledCost(
        string currency,
        List<(Guid TenantId, BillingRange Range)> workspaces,
        BillingUsage usage,
        DateOnly day,
        ExchangeRateTable rates,
        List<string> problems)
    {
        var costs = workspaces.SelectMany(workspace => usage.Costs(workspace.TenantId, workspace.Range)).ToList();

        if (costs.Where(row => row.IsEstimate).Sum(row => row.Cost) != 0 || workspaces.Any(workspace => usage.Unpriced(workspace.TenantId, workspace.Range) > 0))
        {
            problems.Add("Some usage is not settled yet, so it is not charged.");
        }

        var total = 0m;

        foreach (var group in costs.Where(row => !row.IsEstimate).GroupBy(row => row.Currency, StringComparer.Ordinal))
        {
            if (rates.Convert(group.Sum(row => row.Cost), group.Key, currency, day) is not { } converted)
            {
                problems.Add(MissingRate(group.Key, currency, day));
                return null;
            }

            total += converted;
        }

        return total;
    }

    public static string MissingRate(string from, string to, DateOnly day)
    {
        return $"There is no exchange rate between {from} and {to} on {Day(day)}.";
    }

    public static string Day(DateOnly day)
    {
        return day.ToString("d MMM yyyy", CultureInfo.InvariantCulture);
    }
}
