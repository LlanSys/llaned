using LE.Domain.Features.ControlPlane.Billing;
using LE.Domain.Features.ControlPlane.Billing.Entities;
using LE.Domain.Features.ControlPlane.Billing.Enums;
using LE.Domain.Features.ControlPlane.Contracts;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace LE.Infrastructure.Features.ControlPlane.Billing;

/// <summary>
/// Opens the monthly and yearly periods that have begun since a client's first plan. Safe to run on several hosts at once:
/// an account's period start is unique. Staff enter the terms of termly clients.
/// </summary>
internal sealed class BillingPeriodOpener(IServiceScopeFactory scopes, TimeProvider clock)
{
    public async Task<int> OpenAsync(Guid? accountId, CancellationToken cancellationToken)
    {
        var missing = await FindMissingAsync(accountId, cancellationToken).ConfigureAwait(false);
        var opened = 0;

        foreach (var period in missing)
        {
            opened += await AddOnceAsync(period, cancellationToken).ConfigureAwait(false) ? 1 : 0;
        }

        return opened;
    }

    private async Task<List<BillingPeriod>> FindMissingAsync(Guid? accountId, CancellationToken cancellationToken)
    {
        var scope = scopes.CreateAsyncScope();
        await using var lifetime = scope.ConfigureAwait(false);
        var work = scope.ServiceProvider.GetRequiredService<IControlPlaneUnitOfWork>();
        var today = BillingCalendar.DayOf(clock.GetUtcNow());

        var accounts = await work.BillingAccounts.ListAsync(query => query
            .Where(account => account.PeriodKind != BillingPeriodKind.Term && (accountId == null || account.Id == accountId)),
            cancellationToken).ConfigureAwait(false);

        var ids = accounts.Select(account => account.Id).ToList();
        var firstDays = (await work.AccountPlans.ListAsync(query => query
            .Where(plan => ids.Contains(plan.BillingAccountId))
            .GroupBy(plan => plan.BillingAccountId)
            .Select(group => new { AccountId = group.Key, FirstDay = group.Min(plan => plan.StartsOn) }), cancellationToken).ConfigureAwait(false))
            .ToDictionary(row => row.AccountId, row => row.FirstDay);

        var existing = (await work.BillingPeriods.ListAsync(query => query
            .Where(period => ids.Contains(period.BillingAccountId)), cancellationToken).ConfigureAwait(false))
            .ToLookup(period => period.BillingAccountId, period => period.Range);

        return
        [
            .. from account in accounts
               where firstDays.ContainsKey(account.Id)
               from range in BillingCalendar.PeriodsUntil(account.PeriodKind, firstDays[account.Id], today)
               where (account.EndsOn is null || range.Start <= account.EndsOn) && !existing[account.Id].Any(range.Overlaps)
               select new BillingPeriod { BillingAccountId = account.Id, StartsOn = range.Start, EndsOn = range.End }
        ];
    }

    private async Task<bool> AddOnceAsync(BillingPeriod period, CancellationToken cancellationToken)
    {
        var scope = scopes.CreateAsyncScope();
        await using var lifetime = scope.ConfigureAwait(false);
        var work = scope.ServiceProvider.GetRequiredService<IControlPlaneUnitOfWork>();

        try
        {
            await work.BillingPeriods.CreateAsync(period, cancellationToken).ConfigureAwait(false);
            await work.CompleteAsync(cancellationToken).ConfigureAwait(false);
            return true;
        }
        catch (DbUpdateException exception) when (BillingWriter.IsDuplicate(exception))
        {
            // Another host opened it first.
            return false;
        }
    }
}
