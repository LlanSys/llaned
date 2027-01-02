using System.Globalization;
using LE.Application.Features.ControlPlane.Billing.Commands;
using LE.Domain.Features.ControlPlane.Billing;
using LE.Domain.Features.ControlPlane.Billing.Entities;
using LE.Domain.Features.ControlPlane.Billing.Enums;
using LE.Domain.Features.ControlPlane.Contracts;
using LE.SharedKernel.Dtos.Common;
using MediatR;

namespace LE.Infrastructure.Features.ControlPlane.Billing.CommandHandlers;

/// <summary>Changes to a client's billing account: its details, workspaces, plans and terms.</summary>
internal sealed class BillingAccountHandler(IControlPlaneUnitOfWork work, BillingWriter writer, BillingPeriodOpener periods) :
    IRequestHandler<SaveBillingAccountCommand, AppResponse<Guid>>,
    IRequestHandler<LinkBillingWorkspaceCommand, AppResponse<Guid>>,
    IRequestHandler<EndBillingWorkspaceCommand, AppResponse<bool>>,
    IRequestHandler<RemoveBillingWorkspaceCommand, AppResponse<bool>>,
    IRequestHandler<AssignAccountPlanCommand, AppResponse<Guid>>,
    IRequestHandler<RemoveAccountPlanCommand, AppResponse<bool>>,
    IRequestHandler<SaveBillingTermCommand, AppResponse<Guid>>,
    IRequestHandler<RemoveBillingTermCommand, AppResponse<bool>>
{
    private const string NoAccount = "The billing account was not found.";
    private const string Invoiced = "Those days are in a period that is closing or closed, so they cannot change.";

    public async Task<AppResponse<Guid>> Handle(SaveBillingAccountCommand command, CancellationToken cancellationToken)
    {
        var request = command.Request;
        var name = request.LegalName.Trim();
        var kind = Enum.Parse<BillingPeriodKind>(request.PeriodKind);

        if (await work.BillingAccounts.AnyAsync(account => account.LegalName == name && account.Id != command.Id, cancellationToken).ConfigureAwait(false))
        {
            return AppResponses.Failure<Guid>("Another billing account has this legal name.");
        }

        BillingAccount? account;

        if (command.Id is { } id)
        {
            account = await work.BillingAccounts.FindByIdAsync(id, cancellationToken).ConfigureAwait(false);

            if (account is null)
            {
                return AppResponses.NotFound<Guid>(NoAccount);
            }

            if (!string.Equals(Convert.ToBase64String(account.RowVersion), request.Version, StringComparison.Ordinal))
            {
                return AppResponses.Failure<Guid>("Someone else changed this account. Reload and try again.");
            }

            var fixedTerms = !string.Equals(account.Currency, request.Currency, StringComparison.Ordinal) || account.PeriodKind != kind;

            if (!string.Equals(account.Currency, request.Currency, StringComparison.Ordinal) && await work.BillingPayments.AnyAsync(payment => payment.BillingAccountId == id, cancellationToken).ConfigureAwait(false))
            {
                return AppResponses.Failure<Guid>("The currency cannot change once a payment is recorded in it.");
            }

            if (fixedTerms && (await work.AccountPlans.AnyAsync(plan => plan.BillingAccountId == id, cancellationToken).ConfigureAwait(false)
                || await work.BillingPeriods.AnyAsync(period => period.BillingAccountId == id, cancellationToken).ConfigureAwait(false)))
            {
                return AppResponses.Failure<Guid>("The currency and billing period cannot change once the account has a price plan or a term.");
            }

            if (request.EndsOn != account.EndsOn && await EndTouchesInvoiceAsync(account, request.EndsOn, cancellationToken).ConfigureAwait(false))
            {
                return AppResponses.Failure<Guid>(Invoiced);
            }

            account.LegalName = name;
            account.Currency = request.Currency;
        }
        else
        {
            account = new BillingAccount { LegalName = name, Currency = request.Currency };
            await work.BillingAccounts.CreateAsync(account, cancellationToken).ConfigureAwait(false);
        }

        account.PeriodKind = kind;
        account.TaxPin = string.IsNullOrWhiteSpace(request.TaxPin) ? null : request.TaxPin.Trim();
        account.BillingEmails = [.. request.BillingEmails.Select(email => email.Trim()).Distinct(StringComparer.OrdinalIgnoreCase)];
        account.PaymentDays = request.PaymentDays;
        account.AutomaticSending = request.AutomaticSending;
        account.EndsOn = request.EndsOn;

        // Months and years that opened after the new last day would otherwise still be charged a minimum.
        if (request.EndsOn is { } end)
        {
            await DropOpenPeriodsAsync(account, end, cancellationToken).ConfigureAwait(false);
        }

        var ends = request.EndsOn is { } last ? $" The contract ends on {BillingBook.Day(last)}." : string.Empty;
        var response = await writer.SaveAsync(account.Id, (command.Id is null ? "Added the account." : "Changed the account's details.") + ends, request.Reason,
            cancellationToken, account).ConfigureAwait(false);

        if (response.IsSuccess)
        {
            await periods.OpenAsync(account.Id, cancellationToken).ConfigureAwait(false);
        }

        return response;
    }

    public async Task<AppResponse<Guid>> Handle(LinkBillingWorkspaceCommand command, CancellationToken cancellationToken)
    {
        var request = command.Request;
        var account = await work.BillingAccounts.FindByIdAsync(command.AccountId, cancellationToken).ConfigureAwait(false);
        var tenant = await work.Tenants.FindByIdAsync(request.TenantId, cancellationToken).ConfigureAwait(false);

        if (account is null)
        {
            return AppResponses.NotFound<Guid>(NoAccount);
        }

        if (tenant is not { IsCustomerWorkspace: true })
        {
            return AppResponses.Failure<Guid>("Choose a customer workspace. Demo and platform workspaces are never charged.");
        }

        if (await work.BillingAccountWorkspaces.AnyAsync(link => link.TenantId == tenant.Id && (link.EndsOn == null || link.EndsOn >= request.StartsOn), cancellationToken)
            .ConfigureAwait(false))
        {
            return AppResponses.Failure<Guid>("An account already pays for this workspace on or after that date. End that first.");
        }

        if (await IsInvoicedAsync(account.Id, new BillingRange(request.StartsOn, DateOnly.MaxValue), cancellationToken).ConfigureAwait(false))
        {
            return AppResponses.Failure<Guid>(Invoiced);
        }

        var added = new BillingAccountWorkspace { BillingAccountId = account.Id, TenantId = tenant.Id, StartsOn = request.StartsOn };
        await work.BillingAccountWorkspaces.CreateAsync(added, cancellationToken).ConfigureAwait(false);
        return await writer.SaveAsync(added.Id, $"Pays for {tenant.DisplayName} from {BillingBook.Day(request.StartsOn)}.", request.Reason, cancellationToken, account)
            .ConfigureAwait(false);
    }

    public async Task<AppResponse<bool>> Handle(EndBillingWorkspaceCommand command, CancellationToken cancellationToken)
    {
        var (account, link) = await FindLinkAsync(command.AccountId, command.LinkId, cancellationToken).ConfigureAwait(false);

        if (account is null || link is null)
        {
            return AppResponses.NotFound<bool>("The workspace is not on this account.");
        }

        var last = command.Request.EndsOn;

        if (last < link.StartsOn)
        {
            return AppResponses.Failure<bool>("The last day must not be before the first day.");
        }

        // An ended link may only be shortened: another account may already pay from the day after.
        if (link.EndsOn is { } current && last > current)
        {
            return AppResponses.Failure<bool>("To pay for longer, add the workspace again from the next day.");
        }

        if (await IsInvoicedAsync(account.Id, new BillingRange(last.AddDays(1), DateOnly.MaxValue), cancellationToken).ConfigureAwait(false))
        {
            return AppResponses.Failure<bool>(Invoiced);
        }

        link.EndsOn = last;
        var name = await WorkspaceNameAsync(link.TenantId, cancellationToken).ConfigureAwait(false);
        return await writer.SaveAsync(true, $"Stops paying for {name} after {BillingBook.Day(last)}.", command.Request.Reason, cancellationToken, account).ConfigureAwait(false);
    }

    public async Task<AppResponse<bool>> Handle(RemoveBillingWorkspaceCommand command, CancellationToken cancellationToken)
    {
        var (account, link) = await FindLinkAsync(command.AccountId, command.LinkId, cancellationToken).ConfigureAwait(false);

        if (account is null || link is null)
        {
            return AppResponses.NotFound<bool>("The workspace is not on this account.");
        }

        if (await IsInvoicedAsync(account.Id, link.Range, cancellationToken).ConfigureAwait(false))
        {
            return AppResponses.Failure<bool>(Invoiced);
        }

        await work.BillingAccountWorkspaces.DeleteAsync(link.Id, cancellationToken).ConfigureAwait(false);
        var name = await WorkspaceNameAsync(link.TenantId, cancellationToken).ConfigureAwait(false);
        return await writer.SaveAsync(true, $"Removed {name}, added by mistake.", command.Request.Reason, cancellationToken, account).ConfigureAwait(false);
    }

    public async Task<AppResponse<Guid>> Handle(AssignAccountPlanCommand command, CancellationToken cancellationToken)
    {
        var request = command.Request;
        var account = await work.BillingAccounts.FindByIdAsync(command.AccountId, cancellationToken).ConfigureAwait(false);
        var plan = await work.PricePlans.FirstOrDefaultAsync(item => item.Id == request.PlanId, cancellationToken).ConfigureAwait(false);

        if (account is null)
        {
            return AppResponses.NotFound<Guid>(NoAccount);
        }

        if (plan is not { IsRetired: false })
        {
            return AppResponses.Failure<Guid>("Choose a price plan that is not retired.");
        }

        if (!string.Equals(plan.Currency, account.Currency, StringComparison.Ordinal) || plan.PeriodKind != account.PeriodKind)
        {
            return AppResponses.Failure<Guid>("The plan must have the account's currency and billing period.");
        }

        if (await IsInvoicedAsync(account.Id, new BillingRange(request.StartsOn, DateOnly.MaxValue), cancellationToken).ConfigureAwait(false))
        {
            return AppResponses.Failure<Guid>(Invoiced);
        }

        var version = (await work.PricePlanVersions.FirstOrDefaultAsync(query => query
            .Where(item => item.PricePlanId == plan.Id)
            .OrderByDescending(item => item.Number)
            .Select(item => item), cancellationToken).ConfigureAwait(false))!;

        var assigned = new AccountPlan
        {
            BillingAccountId = account.Id,
            PricePlanVersionId = version.Id,
            StartsOn = request.StartsOn,
            DiscountPercent = request.DiscountPercent,
            CreatedAt = writer.Now,
            CreatedBy = writer.ActorId
        };

        await work.AccountPlans.CreateAsync(assigned, cancellationToken).ConfigureAwait(false);
        var discount = request.DiscountPercent > 0 ? string.Create(CultureInfo.InvariantCulture, $" with a {request.DiscountPercent:0.####}% discount") : string.Empty;
        var response = await writer.SaveAsync(assigned.Id, $"On {plan.Name}, version {version.Number}, from {BillingBook.Day(request.StartsOn)}{discount}.", request.Reason,
            cancellationToken, account).ConfigureAwait(false);

        if (response.IsSuccess)
        {
            await periods.OpenAsync(account.Id, cancellationToken).ConfigureAwait(false);
        }

        return response;
    }

    public async Task<AppResponse<bool>> Handle(RemoveAccountPlanCommand command, CancellationToken cancellationToken)
    {
        var account = await work.BillingAccounts.FindByIdAsync(command.AccountId, cancellationToken).ConfigureAwait(false);
        var plans = await work.AccountPlans.ListAsync(query => query.Where(plan => plan.BillingAccountId == command.AccountId), cancellationToken).ConfigureAwait(false);
        var removed = plans.FirstOrDefault(plan => plan.Id == command.AccountPlanId);

        if (account is null || removed is null)
        {
            return AppResponses.NotFound<bool>("The plan is not on this account.");
        }

        if (await IsInvoicedAsync(account.Id, new BillingRange(removed.StartsOn, DateOnly.MaxValue), cancellationToken).ConfigureAwait(false))
        {
            return AppResponses.Failure<bool>(Invoiced);
        }

        await work.AccountPlans.DeleteAsync(removed.Id, cancellationToken).ConfigureAwait(false);

        // Months and years follow the first plan's date, so the ones it opened go with it.
        if (removed.StartsOn == plans.Min(plan => plan.StartsOn))
        {
            await DropOpenPeriodsAsync(account, DateOnly.MinValue, cancellationToken).ConfigureAwait(false);
        }

        var response = await writer.SaveAsync(true, $"Removed the plan that started on {BillingBook.Day(removed.StartsOn)}, added by mistake.", command.Request.Reason,
            cancellationToken, account).ConfigureAwait(false);

        if (response.IsSuccess)
        {
            await periods.OpenAsync(account.Id, cancellationToken).ConfigureAwait(false);
        }

        return response;
    }

    public async Task<AppResponse<Guid>> Handle(SaveBillingTermCommand command, CancellationToken cancellationToken)
    {
        var term = new BillingRange(command.Request.StartsOn, command.Request.EndsOn);
        var account = await work.BillingAccounts.FindByIdAsync(command.AccountId, cancellationToken).ConfigureAwait(false);

        if (account is null)
        {
            return AppResponses.NotFound<Guid>(NoAccount);
        }

        if (account.PeriodKind != BillingPeriodKind.Term)
        {
            return AppResponses.Failure<Guid>("Only a client billed by term has terms. Months and years open by themselves.");
        }

        if (term.Days > 366)
        {
            return AppResponses.Failure<Guid>("A term cannot be longer than a year.");
        }

        if (await work.BillingPeriods.AnyAsync(period => period.BillingAccountId == account.Id && period.Id != command.PeriodId
            && period.StartsOn <= term.End && period.EndsOn >= term.Start, cancellationToken).ConfigureAwait(false))
        {
            return AppResponses.Failure<Guid>("The term overlaps another one.");
        }

        BillingPeriod? saved;

        if (command.PeriodId is { } id)
        {
            saved = await work.BillingPeriods.FindByIdAsync(id, cancellationToken).ConfigureAwait(false);

            if (saved is null || saved.BillingAccountId != account.Id)
            {
                return AppResponses.NotFound<Guid>("The term was not found.");
            }

            if (saved.State != BillingPeriodState.Open)
            {
                return AppResponses.Failure<Guid>(Invoiced);
            }

            saved.StartsOn = term.Start;
            saved.EndsOn = term.End;
        }
        else
        {
            saved = new BillingPeriod { BillingAccountId = account.Id, StartsOn = term.Start, EndsOn = term.End };
            await work.BillingPeriods.CreateAsync(saved, cancellationToken).ConfigureAwait(false);
        }

        return await writer.SaveAsync(saved.Id, $"{(command.PeriodId is null ? "Added" : "Changed")} a term: {BillingBook.Day(term.Start)} to {BillingBook.Day(term.End)}.",
            command.Request.Reason, cancellationToken, account).ConfigureAwait(false);
    }

    public async Task<AppResponse<bool>> Handle(RemoveBillingTermCommand command, CancellationToken cancellationToken)
    {
        var account = await work.BillingAccounts.FindByIdAsync(command.AccountId, cancellationToken).ConfigureAwait(false);
        var term = await work.BillingPeriods.FindByIdAsync(command.PeriodId, cancellationToken).ConfigureAwait(false);

        if (account is not { PeriodKind: BillingPeriodKind.Term } || term is null || term.BillingAccountId != account.Id)
        {
            return AppResponses.NotFound<bool>("The term was not found.");
        }

        if (term.State != BillingPeriodState.Open)
        {
            return AppResponses.Failure<bool>(Invoiced);
        }

        if (await work.Invoices.AnyAsync(invoice => invoice.BillingPeriodId == term.Id, cancellationToken).ConfigureAwait(false))
        {
            return AppResponses.Failure<bool>("This term had an invoice, so it stays on record.");
        }

        await work.BillingPeriods.DeleteAsync(term.Id, cancellationToken).ConfigureAwait(false);
        return await writer.SaveAsync(true, $"Removed the term {BillingBook.Day(term.StartsOn)} to {BillingBook.Day(term.EndsOn)}.", command.Request.Reason,
            cancellationToken, account).ConfigureAwait(false);
    }

    /// <summary>
    /// Removes the open periods that start after a day. Terms stay, because staff entered them, and so do periods that had an
    /// invoice, because it names them.
    /// </summary>
    private async Task DropOpenPeriodsAsync(BillingAccount account, DateOnly after, CancellationToken cancellationToken)
    {
        if (account.PeriodKind == BillingPeriodKind.Term)
        {
            return;
        }

        var invoiced = await work.Invoices.ListAsync(query => query.Where(invoice => invoice.BillingAccountId == account.Id).Select(invoice => invoice.BillingPeriodId).Distinct(),
            cancellationToken).ConfigureAwait(false);

        var ids = await work.BillingPeriods.ListAsync(query => query
            .Where(period => period.BillingAccountId == account.Id && period.State == BillingPeriodState.Open && period.StartsOn > after && !invoiced.Contains(period.Id))
            .Select(period => period.Id), cancellationToken).ConfigureAwait(false);

        foreach (var id in ids)
        {
            await work.BillingPeriods.DeleteAsync(id, cancellationToken).ConfigureAwait(false);
        }
    }

    private async Task<(BillingAccount? Account, BillingAccountWorkspace? Link)> FindLinkAsync(Guid accountId, Guid linkId, CancellationToken cancellationToken)
    {
        var account = await work.BillingAccounts.FindByIdAsync(accountId, cancellationToken).ConfigureAwait(false);
        var link = await work.BillingAccountWorkspaces.FindByIdAsync(linkId, cancellationToken).ConfigureAwait(false);
        return (account, link?.BillingAccountId == accountId ? link : null);
    }

    private async Task<string> WorkspaceNameAsync(Guid tenantId, CancellationToken cancellationToken)
    {
        return (await work.Tenants.FindByIdAsync(tenantId, cancellationToken).ConfigureAwait(false))?.DisplayName ?? "a workspace";
    }

    /// <summary>Whether a period that is no longer open includes any of these days.</summary>
    private Task<bool> IsInvoicedAsync(Guid accountId, BillingRange days, CancellationToken cancellationToken)
    {
        return work.BillingPeriods.AnyAsync(period => period.BillingAccountId == accountId && period.State != BillingPeriodState.Open
            && period.StartsOn <= days.End && period.EndsOn >= days.Start, cancellationToken);
    }

    private Task<bool> EndTouchesInvoiceAsync(BillingAccount account, DateOnly? newEnd, CancellationToken cancellationToken)
    {
        var earliest = new[] { account.EndsOn, newEnd }.OfType<DateOnly>().Min();
        return IsInvoicedAsync(account.Id, new BillingRange(earliest.AddDays(1), DateOnly.MaxValue), cancellationToken);
    }
}
