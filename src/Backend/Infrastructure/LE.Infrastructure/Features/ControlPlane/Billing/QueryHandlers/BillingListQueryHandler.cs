using LE.Application.Features.ControlPlane.Billing.Queries;
using LE.Domain.Features.ControlPlane.Billing;
using LE.Domain.Features.ControlPlane.Billing.Entities;
using LE.Domain.Features.ControlPlane.Billing.Enums;
using LE.Domain.Features.ControlPlane.Contracts;
using LE.Domain.Features.ControlPlane.Tenants.Entities;
using LE.SharedKernel.Dtos.Common;
using LE.SharedKernel.Features.ControlPlane.Billing.Dtos;
using MediatR;

namespace LE.Infrastructure.Features.ControlPlane.Billing.QueryHandlers;

/// <summary>The paged lists behind the billing screens.</summary>
internal sealed class BillingListQueryHandler(IControlPlaneUnitOfWork work) :
    IRequestHandler<GetPricePlansQuery, AppResponse<BillingPage<PricePlanResponse>>>,
    IRequestHandler<GetExchangeRatesQuery, AppResponse<BillingPage<ExchangeRateResponse>>>,
    IRequestHandler<GetTaxRatesQuery, AppResponse<BillingPage<TaxRateResponse>>>,
    IRequestHandler<GetProviderPricesQuery, AppResponse<BillingPage<ProviderPriceResponse>>>,
    IRequestHandler<GetUsageCostsQuery, AppResponse<BillingPage<UsageCostResponse>>>,
    IRequestHandler<GetBillableScriptsQuery, AppResponse<BillingPage<BillableScriptResponse>>>,
    IRequestHandler<GetBillingChangesQuery, AppResponse<BillingPage<BillingChangeResponse>>>
{
    public async Task<AppResponse<BillingPage<PricePlanResponse>>> Handle(GetPricePlansQuery request, CancellationToken cancellationToken)
    {
        IQueryable<PricePlan> Filter(IQueryable<PricePlan> query)
        {
            return string.IsNullOrWhiteSpace(request.Search) ? query : work.PricePlans.WhereAnyContains(query, request.Search, plan => plan.Name);
        }

        var total = await work.PricePlans.CountAsync(Filter, cancellationToken).ConfigureAwait(false);
        var page = ListPaging.Resolve(request.Page, request.PageSize, total);
        var plans = await work.PricePlans.ListAsync(query => Filter(query).OrderBy(plan => plan.IsRetired).ThenBy(plan => plan.Name).Skip(page.Skip).Take(page.PageSize), cancellationToken).ConfigureAwait(false);
        var ids = plans.Select(plan => plan.Id).ToList();
        var versions = await work.PricePlanVersions.ListAsync(query => query.Where(version => ids.Contains(version.PricePlanId)), cancellationToken).ConfigureAwait(false);
        var versionIds = versions.Select(version => version.Id).ToList();
        var clients = await work.AccountPlans.ListAsync(query => query.Where(plan => versionIds.Contains(plan.PricePlanVersionId))
            .Select(plan => new { plan.BillingAccountId, plan.PricePlanVersionId }).Distinct(), cancellationToken).ConfigureAwait(false);

        return AppResponses.Success(new BillingPage<PricePlanResponse>(
        [
            .. plans.Select(plan =>
            {
                var own = versions.Where(version => version.PricePlanId == plan.Id).OrderByDescending(version => version.Number).ToList();
                var count = clients.Where(client => own.Any(version => version.Id == client.PricePlanVersionId)).Select(client => client.BillingAccountId).Distinct().Count();
                return new PricePlanResponse(plan.Id, plan.Name, plan.Currency, plan.PeriodKind.ToString(), plan.Model.ToString(), plan.IsRetired, count,
                    [.. own.Select(version => new PricePlanVersionResponse(version.Number, Amounts(version, request.ShowMargins), version.PublishedAt))]);
            })
        ], total, page.Page, page.PageSize));
    }

    public async Task<AppResponse<BillingPage<ExchangeRateResponse>>> Handle(GetExchangeRatesQuery request, CancellationToken cancellationToken)
    {
        var total = await work.ExchangeRates.CountAsync(cancellationToken).ConfigureAwait(false);
        var page = ListPaging.Resolve(request.Page, request.PageSize, total);
        var items = await work.ExchangeRates.ListAsync(query => query.OrderByDescending(rate => rate.AsOf).ThenByDescending(rate => rate.CreatedAt).Skip(page.Skip).Take(page.PageSize)
            .Select(rate => new ExchangeRateResponse(rate.Id, rate.FromCurrency, rate.ToCurrency, rate.Rate, rate.AsOf, rate.Source, rate.CreatedAt)), cancellationToken).ConfigureAwait(false);

        return AppResponses.Success(new BillingPage<ExchangeRateResponse>(items, total, page.Page, page.PageSize));
    }

    public async Task<AppResponse<BillingPage<TaxRateResponse>>> Handle(GetTaxRatesQuery request, CancellationToken cancellationToken)
    {
        var total = await work.TaxRates.CountAsync(cancellationToken).ConfigureAwait(false);
        var page = ListPaging.Resolve(request.Page, request.PageSize, total);
        var items = await work.TaxRates.ListAsync(query => query.OrderBy(rate => rate.Code).ThenByDescending(rate => rate.EffectiveFrom).ThenByDescending(rate => rate.CreatedAt)
            .Skip(page.Skip).Take(page.PageSize).Select(rate => new TaxRateResponse(rate.Id, rate.Code, rate.Name, rate.Percent, rate.EffectiveFrom)), cancellationToken).ConfigureAwait(false);

        return AppResponses.Success(new BillingPage<TaxRateResponse>(items, total, page.Page, page.PageSize));
    }

    public async Task<AppResponse<BillingPage<ProviderPriceResponse>>> Handle(GetProviderPricesQuery request, CancellationToken cancellationToken)
    {
        IQueryable<ProviderPrice> Filter(IQueryable<ProviderPrice> query)
        {
            return string.IsNullOrWhiteSpace(request.Search) ? query : work.ProviderPrices.WhereAnyContains(query, request.Search, price => price.Provider, price => price.Model);
        }

        var total = await work.ProviderPrices.CountAsync(Filter, cancellationToken).ConfigureAwait(false);
        var page = ListPaging.Resolve(request.Page, request.PageSize, total);
        var items = await work.ProviderPrices.ListAsync(query => Filter(query).OrderBy(price => price.Provider).ThenBy(price => price.Model).ThenByDescending(price => price.EffectiveFrom)
            .Skip(page.Skip).Take(page.PageSize)
            .Select(price => new ProviderPriceResponse(price.Id, price.Provider, price.Model, price.Unit, price.InputPrice, price.OutputPrice, price.PerQuantity, price.Currency,
                price.EffectiveFrom, price.Source)), cancellationToken).ConfigureAwait(false);

        return AppResponses.Success(new BillingPage<ProviderPriceResponse>(items, total, page.Page, page.PageSize));
    }

    /// <summary>The entries that count now: a corrected entry and its reversal are left out, and the correction is shown instead.</summary>
    public async Task<AppResponse<BillingPage<UsageCostResponse>>> Handle(GetUsageCostsQuery request, CancellationToken cancellationToken)
    {
        var tenantIds = await MatchingWorkspacesAsync(request.Search, cancellationToken).ConfigureAwait(false);
        var (from, to) = Bounds(request.Month);

        IQueryable<UsageCostEntry> Filter(IQueryable<UsageCostEntry> query)
        {
            var current = query.Where(entry => entry.Kind != UsageCostKind.Reversal && !query.Any(other => other.CorrectsEntryId == entry.Id)
                && (from == null || entry.OccurredAt >= from) && (to == null || entry.OccurredAt < to) && (tenantIds == null || tenantIds.Contains(entry.TenantId)));

            return request.NeedsAttention ? current.Where(entry => entry.State == UsageCostState.Unknown || (entry.State == UsageCostState.Settled && entry.Cost == null)) : current;
        }

        var total = await work.UsageCostEntries.CountAsync(Filter, cancellationToken).ConfigureAwait(false);
        var page = ListPaging.Resolve(request.Page, request.PageSize, total);
        var entries = await work.UsageCostEntries.ListAsync(query => Filter(query).OrderByDescending(entry => entry.OccurredAt).ThenByDescending(entry => entry.Id).Skip(page.Skip).Take(page.PageSize), cancellationToken)
            .ConfigureAwait(false);

        var names = await WorkspaceNamesAsync(entries.Select(entry => entry.TenantId), cancellationToken).ConfigureAwait(false);

        return AppResponses.Success(new BillingPage<UsageCostResponse>(
            [.. entries.Select(entry => new UsageCostResponse(entry.Id, names.GetValueOrDefault(entry.TenantId, "Unknown workspace"), entry.Provider, entry.Model, entry.Unit, entry.InputQuantity,
                entry.OutputQuantity, entry.Cost, entry.Currency, entry.State.ToString(), entry.Kind == UsageCostKind.Correction, entry.IsHistorical,
                entry.State == UsageCostState.Unknown || (entry.State == UsageCostState.Settled && entry.Cost is null), entry.OccurredAt, entry.RequestId))],
            total, page.Page, page.PageSize));
    }

    /// <summary>One row for each script, showing its newest entry.</summary>
    public async Task<AppResponse<BillingPage<BillableScriptResponse>>> Handle(GetBillableScriptsQuery request, CancellationToken cancellationToken)
    {
        var scriptId = Guid.TryParse(request.Search?.Trim(), out var parsed) ? parsed : (Guid?)null;
        var tenantIds = scriptId is null ? await MatchingWorkspacesAsync(request.Search, cancellationToken).ConfigureAwait(false) : null;
        var (from, to) = Bounds(request.Month);

        IQueryable<BillableUnitEntry> Filter(IQueryable<BillableUnitEntry> query)
        {
            return query.Where(entry => entry.Unit == UsageUnits.ScriptGraded && !query.Any(other => other.ReversesEntryId == entry.Id)
                && (from == null || entry.OccurredAt >= from) && (to == null || entry.OccurredAt < to)
                && (scriptId == null || entry.SourceId == scriptId) && (tenantIds == null || tenantIds.Contains(entry.TenantId)));
        }

        var total = await work.BillableUnitEntries.CountAsync(Filter, cancellationToken).ConfigureAwait(false);
        var page = ListPaging.Resolve(request.Page, request.PageSize, total);
        var entries = await work.BillableUnitEntries.ListAsync(query => Filter(query).OrderByDescending(entry => entry.OccurredAt).ThenByDescending(entry => entry.Id).Skip(page.Skip).Take(page.PageSize), cancellationToken)
            .ConfigureAwait(false);

        var names = await WorkspaceNamesAsync(entries.Select(entry => entry.TenantId), cancellationToken).ConfigureAwait(false);

        return AppResponses.Success(new BillingPage<BillableScriptResponse>(
            [.. entries.Select(entry => new BillableScriptResponse(entry.Id, names.GetValueOrDefault(entry.TenantId, "Unknown workspace"), entry.SourceId, entry.OccurredAt,
                entry.Quantity > 0 && !entry.IsHistorical, entry.IsHistorical))],
            total, page.Page, page.PageSize));
    }

    public async Task<AppResponse<BillingPage<BillingChangeResponse>>> Handle(GetBillingChangesQuery request, CancellationToken cancellationToken)
    {
        IQueryable<BillingChange> Filter(IQueryable<BillingChange> query)
        {
            return query.Where(change => (request.AccountId == null || change.BillingAccountId == request.AccountId) && (request.ShowCosts || !change.ShowsCosts));
        }

        var total = await work.BillingChanges.CountAsync(Filter, cancellationToken).ConfigureAwait(false);
        var page = ListPaging.Resolve(request.Page, request.PageSize, total);
        var items = await work.BillingChanges.ListAsync(query => Filter(query).OrderByDescending(change => change.ChangedAt).ThenByDescending(change => change.Id).Skip(page.Skip).Take(page.PageSize)
            .Select(change => new BillingChangeResponse(change.Id, change.BillingAccountId, change.Summary, change.Reason, change.ChangedAt, change.ChangedByName)), cancellationToken).ConfigureAwait(false);

        return AppResponses.Success(new BillingPage<BillingChangeResponse>(items, total, page.Page, page.PageSize));
    }

    private static PricePlanAmounts Amounts(PricePlanVersion version, bool showMargins)
    {
        return new PricePlanAmounts(version.BaseFee, version.IncludedScripts, version.ExtraScriptPrice, version.MinimumCharge, showMargins ? version.MarkupPercent : null,
            showMargins ? version.TargetMarginPercent : null, version.TaxCode);
    }

    private static (DateTimeOffset? From, DateTimeOffset? To) Bounds(DateOnly? month)
    {
        if (month is not { } day)
        {
            return (null, null);
        }

        var range = BillingCalendar.MonthOf(day);
        return (BillingCalendar.StartOf(range.Start), BillingCalendar.StartOf(range.End.AddDays(1)));
    }

    /// <summary>Null when there is no search, which means every workspace.</summary>
    private async Task<List<Guid>?> MatchingWorkspacesAsync(string? search, CancellationToken cancellationToken)
    {
        return string.IsNullOrWhiteSpace(search)
            ? null
            : await work.Tenants.ListAsync(query => work.Tenants.WhereAnyContains(query, search, tenant => tenant.DisplayName, tenant => tenant.CustomerReference)
                .Select(tenant => tenant.Id), cancellationToken).ConfigureAwait(false);
    }

    private async Task<Dictionary<Guid, string>> WorkspaceNamesAsync(IEnumerable<Guid> tenantIds, CancellationToken cancellationToken)
    {
        var ids = tenantIds.Distinct().ToList();
        return (await work.Tenants.ListAsync(query => query.Where(tenant => ids.Contains(tenant.Id)).Select(tenant => new { tenant.Id, tenant.DisplayName }), cancellationToken).ConfigureAwait(false))
            .ToDictionary(tenant => tenant.Id, tenant => tenant.DisplayName);
    }
}
