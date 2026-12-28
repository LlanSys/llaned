using System.Globalization;
using LE.Application.Features.ControlPlane.Billing.Commands;
using LE.Domain.Features.ControlPlane.Billing;
using LE.Domain.Features.ControlPlane.Billing.Enums;
using LE.Domain.Features.ControlPlane.Contracts;
using LE.Infrastructure.Features.ControlPlane.Billing.Invoices;
using LE.SharedKernel.Dtos.Common;
using MediatR;

namespace LE.Infrastructure.Features.ControlPlane.Billing.CommandHandlers;

/// <summary>Puts ledger mistakes right by adding rows. The ledger's unique keys stop two people correcting the same row.</summary>
internal sealed class UsageCorrectionHandler(IControlPlaneUnitOfWork work, BillingWriter writer) :
    IRequestHandler<CorrectUsageCostCommand, AppResponse<bool>>,
    IRequestHandler<ReverseBillableScriptCommand, AppResponse<bool>>
{
    private const string AlreadyCorrected = "This entry was already corrected. Correct the newest entry instead.";

    public async Task<AppResponse<bool>> Handle(CorrectUsageCostCommand command, CancellationToken cancellationToken)
    {
        var entry = await work.UsageCostEntries.FirstOrDefaultAsync(item => item.Id == command.EntryId, cancellationToken).ConfigureAwait(false);

        if (entry is null)
        {
            return AppResponses.NotFound<bool>("The usage entry was not found.");
        }

        if (entry.State == UsageCostState.Started)
        {
            return AppResponses.Failure<bool>("The call has not finished. Try again after an hour.");
        }

        if (entry.IsHistorical || entry.Kind == UsageCostKind.Reversal)
        {
            return AppResponses.Failure<bool>("This entry cannot be corrected.");
        }

        if (await work.UsageCostEntries.AnyAsync(item => item.CorrectsEntryId == entry.Id, cancellationToken).ConfigureAwait(false))
        {
            return AppResponses.Failure<bool>(AlreadyCorrected);
        }

        if (await IsTooOldAsync(entry.TenantId, entry.OccurredAt, cancellationToken).ConfigureAwait(false))
        {
            return AppResponses.Failure<bool>("This call was invoiced more than a year ago, so its cost cannot change.");
        }

        foreach (var added in entry.Correct(command.Request.Cost, command.Request.Currency, writer.Now))
        {
            await work.UsageCostEntries.CreateAsync(added, cancellationToken).ConfigureAwait(false);
        }

        var before = entry.Cost is { } cost ? string.Create(CultureInfo.InvariantCulture, $"{entry.Currency} {cost:0.########}") : "no cost";
        return await writer.SaveAsync(true, string.Create(CultureInfo.InvariantCulture,
            $"Corrected a {entry.Provider} call of {BillingBook.Day(BillingCalendar.DayOf(entry.OccurredAt))} from {before} to {command.Request.Currency} {command.Request.Cost:0.########}."),
            command.Request.Reason, cancellationToken, showsCosts: true).ConfigureAwait(false);
    }

    public async Task<AppResponse<bool>> Handle(ReverseBillableScriptCommand command, CancellationToken cancellationToken)
    {
        var entry = await work.BillableUnitEntries.FirstOrDefaultAsync(item => item.Id == command.EntryId, cancellationToken).ConfigureAwait(false);

        if (entry is null)
        {
            return AppResponses.NotFound<bool>("The script was not found.");
        }

        if (entry.IsHistorical)
        {
            return AppResponses.Failure<bool>("This script was graded before counting began, so it is never charged.");
        }

        if (await work.BillableUnitEntries.AnyAsync(item => item.ReversesEntryId == entry.Id, cancellationToken).ConfigureAwait(false))
        {
            return AppResponses.Failure<bool>(AlreadyCorrected);
        }

        if (await IsTooOldAsync(entry.TenantId, entry.OccurredAt, cancellationToken).ConfigureAwait(false))
        {
            return AppResponses.Failure<bool>("This script was invoiced more than a year ago, so its charge cannot change.");
        }

        var reversal = entry.Reverse(writer.Now);
        await work.BillableUnitEntries.CreateAsync(reversal, cancellationToken).ConfigureAwait(false);
        return await writer.SaveAsync(true, $"Script {entry.SourceId} is {(reversal.Quantity > 0 ? "charged again" : "not charged")}.", command.Request.Reason, cancellationToken)
            .ConfigureAwait(false);
    }

    /// <summary>
    /// A correction in an invoiced period is charged or given back as an adjustment on the next invoice. That looks back a
    /// limited time, so an older correction would change nothing.
    /// </summary>
    private async Task<bool> IsTooOldAsync(Guid tenantId, DateTimeOffset at, CancellationToken cancellationToken)
    {
        var day = BillingCalendar.DayOf(at);
        var oldest = BillingCalendar.DayOf(writer.Now).AddDays(-InvoiceDrafter.AdjustableDays);
        var accounts = await work.BillingAccountWorkspaces.ListAsync(query => query
            .Where(link => link.TenantId == tenantId && link.StartsOn <= day && (link.EndsOn == null || link.EndsOn >= day))
            .Select(link => link.BillingAccountId), cancellationToken).ConfigureAwait(false);

        return await work.BillingPeriods.AnyAsync(period => accounts.Contains(period.BillingAccountId) && period.State != BillingPeriodState.Open
            && period.StartsOn <= day && period.EndsOn >= day && period.EndsOn < oldest, cancellationToken).ConfigureAwait(false);
    }
}
