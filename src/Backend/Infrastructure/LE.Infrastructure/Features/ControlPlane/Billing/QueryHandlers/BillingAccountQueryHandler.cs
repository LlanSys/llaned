using System.Globalization;
using LE.Application.Features.ControlPlane.Billing.Queries;
using LE.Domain.Features.ControlPlane.Billing;
using LE.Domain.Features.ControlPlane.Billing.Entities;
using LE.Domain.Features.ControlPlane.Billing.Enums;
using LE.Domain.Features.ControlPlane.Billing.Pricing;
using LE.Domain.Features.ControlPlane.Contracts;
using LE.Domain.Features.ControlPlane.Tenants.Entities;
using LE.SharedKernel.Dtos.Common;
using LE.SharedKernel.Features.ControlPlane.Billing.Dtos;
using MediatR;

namespace LE.Infrastructure.Features.ControlPlane.Billing.QueryHandlers;

internal sealed class BillingAccountQueryHandler(IControlPlaneUnitOfWork work, TimeProvider clock) :
    IRequestHandler<GetBillingAccountsQuery, AppResponse<BillingPage<BillingAccountResponse>>>,
    IRequestHandler<GetBillingAccountQuery, AppResponse<BillingAccountDetailResponse>>,
    IRequestHandler<GetBillingWorkspaceOptionsQuery, AppResponse<BillingPage<BillingWorkspaceOption>>>,
    IRequestHandler<GetBillingPeriodsQuery, AppResponse<BillingPage<BillingPeriodResponse>>>,
    IRequestHandler<GetInvoiceCalculationQuery, AppResponse<InvoiceCalculationResponse>>
{
    private DateOnly Today => BillingCalendar.DayOf(clock.GetUtcNow());

    public async Task<AppResponse<BillingPage<BillingAccountResponse>>> Handle(GetBillingAccountsQuery request, CancellationToken cancellationToken)
    {
        IQueryable<BillingAccount> Filter(IQueryable<BillingAccount> query)
        {
            return string.IsNullOrWhiteSpace(request.Search) ? query : work.BillingAccounts.WhereAnyContains(query, request.Search, account => account.LegalName, account => account.TaxPin);
        }

        var total = await work.BillingAccounts.CountAsync(Filter, cancellationToken).ConfigureAwait(false);
        var page = ListPaging.Resolve(request.Page, request.PageSize, total);
        var accounts = await work.BillingAccounts.ListAsync(query => Filter(query).OrderBy(account => account.LegalName).ThenBy(account => account.Id).Skip(page.Skip).Take(page.PageSize), cancellationToken)
            .ConfigureAwait(false);

        return AppResponses.Success(new BillingPage<BillingAccountResponse>(await MapAsync(accounts, cancellationToken).ConfigureAwait(false), total, page.Page, page.PageSize));
    }

    public async Task<AppResponse<BillingAccountDetailResponse>> Handle(GetBillingAccountQuery request, CancellationToken cancellationToken)
    {
        var account = await work.BillingAccounts.FirstOrDefaultAsync(item => item.Id == request.AccountId, cancellationToken).ConfigureAwait(false);

        if (account is null)
        {
            return AppResponses.NotFound<BillingAccountDetailResponse>("The billing account was not found.");
        }

        var links = await work.BillingAccountWorkspaces.ListAsync(query => query.Where(link => link.BillingAccountId == account.Id), cancellationToken).ConfigureAwait(false);
        var tenantIds = links.Select(link => link.TenantId).ToList();
        var tenants = (await work.Tenants.ListAsync(query => query.Where(tenant => tenantIds.Contains(tenant.Id)), cancellationToken).ConfigureAwait(false)).ToDictionary(tenant => tenant.Id);
        var workspaces = links.OrderByDescending(link => link.StartsOn)
            .Select(link => new BillingWorkspaceResponse(link.Id, link.TenantId, tenants[link.TenantId].DisplayName, tenants[link.TenantId].CustomerReference, link.StartsOn, link.EndsOn));

        var plans = await PlansAsync([account.Id], cancellationToken).ConfigureAwait(false);
        return AppResponses.Success(new BillingAccountDetailResponse((await MapAsync([account], cancellationToken).ConfigureAwait(false))[0], [.. workspaces],
            [.. plans.OrderByDescending(item => item.Assigned.StartsOn).ThenByDescending(item => item.Assigned.CreatedAt).Select(item => new AccountPlanResponse(item.Assigned.Id,
                item.Plan.Id, item.Plan.Name, item.Version, item.Assigned.StartsOn, item.Assigned.DiscountPercent, item.Assigned.CreatedAt))]));
    }

    public async Task<AppResponse<BillingPage<BillingWorkspaceOption>>> Handle(GetBillingWorkspaceOptionsQuery request, CancellationToken cancellationToken)
    {
        var paid = await work.BillingAccountWorkspaces.ListAsync(query => query.Where(link => link.EndsOn == null).Select(link => link.TenantId), cancellationToken).ConfigureAwait(false);

        IQueryable<Tenant> Filter(IQueryable<Tenant> query)
        {
            var customers = query.Where(tenant => !tenant.IsDemo && tenant.Id != Tenant.PlatformTenantId && !paid.Contains(tenant.Id));
            return string.IsNullOrWhiteSpace(request.Search) ? customers : work.Tenants.WhereAnyContains(customers, request.Search, tenant => tenant.DisplayName, tenant => tenant.CustomerReference);
        }

        var total = await work.Tenants.CountAsync(Filter, cancellationToken).ConfigureAwait(false);
        var page = ListPaging.Resolve(request.Page, request.PageSize, total);
        var items = await work.Tenants.ListAsync(query => Filter(query).OrderBy(tenant => tenant.DisplayName).ThenBy(tenant => tenant.Id).Skip(page.Skip).Take(page.PageSize)
            .Select(tenant => new BillingWorkspaceOption(tenant.Id, tenant.DisplayName, tenant.CustomerReference)), cancellationToken).ConfigureAwait(false);

        return AppResponses.Success(new BillingPage<BillingWorkspaceOption>(items, total, page.Page, page.PageSize));
    }

    public async Task<AppResponse<BillingPage<BillingPeriodResponse>>> Handle(GetBillingPeriodsQuery request, CancellationToken cancellationToken)
    {
        var total = await work.BillingPeriods.CountAsync(period => period.BillingAccountId == request.AccountId, cancellationToken).ConfigureAwait(false);
        var page = ListPaging.Resolve(request.Page, request.PageSize, total);
        var periods = await work.BillingPeriods.ListAsync(query => query.Where(period => period.BillingAccountId == request.AccountId)
            .OrderByDescending(period => period.StartsOn).Skip(page.Skip).Take(page.PageSize), cancellationToken).ConfigureAwait(false);

        return AppResponses.Success(new BillingPage<BillingPeriodResponse>([.. periods.Select(period => new BillingPeriodResponse(period.Id, period.StartsOn, period.EndsOn, period.State.ToString()))],
            total, page.Page, page.PageSize));
    }

    public async Task<AppResponse<InvoiceCalculationResponse>> Handle(GetInvoiceCalculationQuery request, CancellationToken cancellationToken)
    {
        var period = await work.BillingPeriods.FirstOrDefaultAsync(item => item.Id == request.PeriodId && item.BillingAccountId == request.AccountId, cancellationToken).ConfigureAwait(false);

        if (period is null)
        {
            return AppResponses.NotFound<InvoiceCalculationResponse>("The billing period was not found.");
        }

        var book = await BillingBook.LoadAsync(work, [period.BillingAccountId], Today, cancellationToken).ConfigureAwait(false);
        var tenants = book.Links[period.BillingAccountId].Select(link => link.TenantId).ToList();
        var usage = await BillingUsage.LoadAsync(work, period.Range, tenants, cancellationToken).ConfigureAwait(false);
        var priced = book.Price(period, usage);
        var calculation = priced.Calculation;

        return AppResponses.Success(new InvoiceCalculationResponse(period.Id, priced.Account.LegalName, period.StartsOn, period.EndsOn, priced.Account.Currency,
            priced.Version is null ? null : $"{priced.Plan!.Name}, version {priced.Version.Number}", priced.Scripts, priced.IsRunning,
            [.. calculation?.Lines.Select(line => Map(line, priced)) ?? []], calculation?.Net ?? 0m, calculation?.Tax ?? 0m, calculation?.Total ?? 0m, priced.Problems));
    }

    /// <summary>Never names a cost or markup: these words are what the client will read on its invoice.</summary>
    private static InvoiceLineResponse Map(InvoiceLine line, PricedPeriod priced)
    {
        var percent = line.Quantity.ToString("0.####", CultureInfo.InvariantCulture);
        var included = priced.Version!.IncludedScripts.ToString("N0", CultureInfo.InvariantCulture);

        return line.Kind switch
        {
            InvoiceLineKind.BaseFee => new InvoiceLineResponse(line.Kind.ToString(), priced.ActiveDays == priced.Period.Range.Days
                ? "Base fee" : $"Base fee, {priced.ActiveDays} of {priced.Period.Range.Days} days", null, null, line.Amount),
            InvoiceLineKind.ExtraScripts => new InvoiceLineResponse(line.Kind.ToString(), $"Scripts graded above the {included} included", line.Quantity, line.UnitPrice, line.Amount),
            InvoiceLineKind.Usage => new InvoiceLineResponse(line.Kind.ToString(), "Grading usage", null, null, line.Amount),
            InvoiceLineKind.MinimumCharge => new InvoiceLineResponse(line.Kind.ToString(), "Added to reach the minimum charge", null, null, line.Amount),
            InvoiceLineKind.Discount => new InvoiceLineResponse(line.Kind.ToString(), $"Discount, {percent}%", null, null, line.Amount),
            InvoiceLineKind.Tax => new InvoiceLineResponse(line.Kind.ToString(), $"Tax ({priced.Version.TaxCode}), {percent}%", null, null, line.Amount),
            _ => throw new ArgumentOutOfRangeException(nameof(line), line.Kind, "Unsupported invoice line.")
        };
    }

    private async Task<IReadOnlyList<BillingAccountResponse>> MapAsync(IReadOnlyCollection<BillingAccount> accounts, CancellationToken cancellationToken)
    {
        var ids = accounts.Select(account => account.Id).ToList();
        var today = Today;
        var workspaces = (await work.BillingAccountWorkspaces.ListAsync(query => query
            .Where(link => ids.Contains(link.BillingAccountId) && link.StartsOn <= today && (link.EndsOn == null || link.EndsOn >= today))
            .Select(link => link.BillingAccountId), cancellationToken).ConfigureAwait(false)).CountBy(id => id).ToDictionary();

        var plans = (await PlansAsync(ids, cancellationToken).ConfigureAwait(false)).ToLookup(item => item.Assigned.BillingAccountId);

        return
        [
            .. accounts.Select(account =>
            {
                var current = AccountPlan.For(plans[account.Id].Select(item => item.Assigned), new BillingRange(today, today));
                var plan = plans[account.Id].FirstOrDefault(item => item.Assigned == current);

                return new BillingAccountResponse(account.Id, account.LegalName, account.TaxPin, account.BillingEmails, account.Currency, account.PeriodKind.ToString(),
                    account.PaymentDays, account.AutomaticSending, account.EndsOn, workspaces.GetValueOrDefault(account.Id), plan.Plan?.Name, plans[account.Id].Any(),
                    Convert.ToBase64String(account.RowVersion));
            })
        ];
    }

    private async Task<List<(AccountPlan Assigned, PricePlan Plan, int Version)>> PlansAsync(IReadOnlyCollection<Guid> accountIds, CancellationToken cancellationToken)
    {
        var assigned = await work.AccountPlans.ListAsync(query => query.Where(plan => accountIds.Contains(plan.BillingAccountId)), cancellationToken).ConfigureAwait(false);
        var versionIds = assigned.Select(plan => plan.PricePlanVersionId).Distinct().ToList();
        var versions = (await work.PricePlanVersions.ListAsync(query => query.Where(version => versionIds.Contains(version.Id)), cancellationToken).ConfigureAwait(false)).ToDictionary(version => version.Id);
        var planIds = versions.Values.Select(version => version.PricePlanId).Distinct().ToList();
        var plans = (await work.PricePlans.ListAsync(query => query.Where(plan => planIds.Contains(plan.Id)), cancellationToken).ConfigureAwait(false)).ToDictionary(plan => plan.Id);
        return [.. assigned.Select(plan => (plan, plans[versions[plan.PricePlanVersionId].PricePlanId], versions[plan.PricePlanVersionId].Number))];
    }
}
