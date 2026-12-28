using LE.Domain.Features.ControlPlane.Billing;
using LE.Domain.Features.ControlPlane.Billing.Entities;
using LE.Domain.Features.ControlPlane.Billing.Enums;
using LE.Domain.Features.ControlPlane.Billing.Pricing;
using LE.Domain.Features.ControlPlane.Contracts;
using LE.SharedKernel.Dtos.Common;
using Microsoft.EntityFrameworkCore;

namespace LE.Infrastructure.Features.ControlPlane.Billing.Invoices;

/// <summary>
/// Calculates a period and saves it as a draft. Usage that reached the ledger after an earlier period was invoiced is added
/// as an adjustment, priced as that period was.
/// </summary>
internal sealed class InvoiceDrafter(IControlPlaneUnitOfWork work, BillingWriter writer)
{
    /// <summary>How far back late usage is still charged. Older corrections are refused.</summary>
    public const int AdjustableDays = 366;

    private const string NoPeriod = "The billing period was not found.";

    private DateOnly Today => BillingCalendar.DayOf(writer.Now);

    /// <summary>
    /// Makes the draft. For a client with automatic sending, one that nobody needs to check is approved in the same step.
    /// Of several hosts trying together, only one can move the period on.
    /// </summary>
    public async Task<AppResponse<Guid>> CreateAsync(Guid periodId, string reason, CancellationToken cancellationToken)
    {
        var period = await work.BillingPeriods.FindByIdAsync(periodId, cancellationToken).ConfigureAwait(false);
        var account = period is null ? null : await work.BillingAccounts.FindByIdAsync(period.BillingAccountId, cancellationToken).ConfigureAwait(false);

        if (period is null || account is null)
        {
            return AppResponses.NotFound<Guid>(NoPeriod);
        }

        if (period.State != BillingPeriodState.Open)
        {
            return AppResponses.Failure<Guid>("This period already has an invoice.");
        }

        if (period.EndsOn >= Today)
        {
            return AppResponses.Failure<Guid>("The period has not ended yet.");
        }

        var invoice = Invoice.Create(period, account.Currency, await CalculateAsync(period, cancellationToken).ConfigureAwait(false), writer.Now);
        period.Close();

        if (account.AutomaticSending && invoice.HoldReasons.Count == 0 && invoice.ApprovalProblem is null)
        {
            invoice.Approve(writer.Now);
        }

        await work.Invoices.CreateAsync(invoice, cancellationToken).ConfigureAwait(false);
        var outcome = invoice.State == InvoiceState.Approved ? "Made and approved the invoice" : "Made a draft invoice";
        return await writer.SaveAsync(invoice.Id, $"{outcome} for {InvoiceWording.Period(period.Range)}: {invoice.Currency} {InvoiceWording.Money(invoice.Total)}.",
            reason, cancellationToken, account).ConfigureAwait(false);
    }

    public async Task<InvoiceDraft> CalculateAsync(BillingPeriod period, CancellationToken cancellationToken)
    {
        var oldest = period.EndsOn.AddDays(-AdjustableDays);
        var invoices = await work.Invoices.ListAsync(query => query.Include(invoice => invoice.Items)
            .Where(invoice => invoice.BillingAccountId == period.BillingAccountId && invoice.BillingPeriodId != period.Id && invoice.Kind == InvoiceKind.Invoice
                && invoice.State != InvoiceState.Discarded && invoice.State != InvoiceState.Credited && invoice.EndsOn >= oldest)
            .OrderBy(invoice => invoice.EndsOn), cancellationToken).ConfigureAwait(false);

        var book = await BillingBook.LoadAsync(work, [period.BillingAccountId], Today, cancellationToken).ConfigureAwait(false);
        var links = book.Links[period.BillingAccountId].ToList();
        var span = new BillingRange(invoices.Select(invoice => invoice.StartsOn).Append(period.StartsOn).Min(), invoices.Select(invoice => invoice.EndsOn).Append(period.EndsOn).Max());
        var usage = await BillingUsage.LoadAsync(work, span, [.. links.Select(link => link.TenantId).Distinct()], cancellationToken).ConfigureAwait(false);

        var priced = book.Price(period, usage);
        var adjustments = await AdjustmentsAsync(period, invoices, book, usage, cancellationToken).ConfigureAwait(false);
        var calculation = priced.Input is { } input
            ? InvoiceCalculator.Calculate(input with
            {
                Adjustments = [.. adjustments.Select(item => item.Amount)]
            })
            : null;

        var covered = book.Covered(period.BillingAccountId, period.Range).ToList();
        var last = invoices.Where(invoice => invoice.State != InvoiceState.Draft && invoice.EndsOn < period.StartsOn).MaxBy(invoice => invoice.EndsOn);
        var unresolved = covered.Any(workspace => usage.Unpriced(workspace.TenantId, workspace.Range) > 0 || usage.Costs(workspace.TenantId, workspace.Range).Any(row => row.IsEstimate));

        return new InvoiceDraft(await ClientAsync(priced.Account, period.Range, links, cancellationToken).ConfigureAwait(false), priced.Plan?.Name, priced.Scripts, priced.Rate?.Id,
            priced.IsComplete, InvoiceHold.Reasons(calculation, last?.Total, unresolved, priced.Problems), Items(calculation, priced, adjustments));
    }

    /// <summary>The client's name, PIN and paid workspaces as they are now.</summary>
    public async Task<InvoiceClient> ClientAsync(BillingAccount account, BillingRange period, CancellationToken cancellationToken)
    {
        var links = await work.BillingAccountWorkspaces.ListAsync(query => query.Where(link => link.BillingAccountId == account.Id), cancellationToken).ConfigureAwait(false);
        return await ClientAsync(account, period, links, cancellationToken).ConfigureAwait(false);
    }

    private async Task<InvoiceClient> ClientAsync(BillingAccount account, BillingRange period, IEnumerable<BillingAccountWorkspace> links, CancellationToken cancellationToken)
    {
        var tenantIds = links.Where(link => link.Range.Overlaps(period)).Select(link => link.TenantId).Distinct().ToList();
        var tenants = await work.Tenants.ListAsync(query => query.Where(tenant => tenantIds.Contains(tenant.Id)).OrderBy(tenant => tenant.DisplayName)
            .Select(tenant => new { tenant.DisplayName, tenant.CustomerReference }), cancellationToken).ConfigureAwait(false);

        return new InvoiceClient(account.LegalName, account.TaxPin,
            [.. tenants.Select(tenant => string.IsNullOrWhiteSpace(tenant.CustomerReference) ? tenant.DisplayName : $"{tenant.DisplayName} ({tenant.CustomerReference})")]);
    }

    /// <summary>
    /// For each invoiced period: what it would be charged with today's ledger, less what was charged for it so far. A period
    /// invoiced again after a credit note also gives back adjustments that a later invoice already charged for it.
    /// </summary>
    private async Task<List<Adjustment>> AdjustmentsAsync(
        BillingPeriod period,
        List<Invoice> invoices,
        BillingBook book,
        BillingUsage usage,
        CancellationToken cancellationToken)
    {
        // Read apart from the invoices above, because an adjustment can sit on an older invoice than they reach back to.
        var adjusted = (await work.Invoices.ListAsync(query => query
            .Where(invoice => invoice.BillingAccountId == period.BillingAccountId && invoice.BillingPeriodId != period.Id && invoice.Kind == InvoiceKind.Invoice
                && invoice.State != InvoiceState.Discarded && invoice.State != InvoiceState.Credited)
            .SelectMany(invoice => invoice.Items)
            .Where(item => item.AdjustsPeriodId != null)
            .GroupBy(item => item.AdjustsPeriodId!.Value)
            .Select(group => new { PeriodId = group.Key, Amount = group.Sum(item => item.Amount) }), cancellationToken).ConfigureAwait(false))
            .ToDictionary(row => row.PeriodId, row => row.Amount);

        var rateIds = invoices.Select(invoice => invoice.ExchangeRateId).OfType<Guid>().Distinct().ToList();
        var rates = (await work.ExchangeRates.ListAsync(query => query.Where(rate => rateIds.Contains(rate.Id)), cancellationToken).ConfigureAwait(false)).ToDictionary(rate => rate.Id);
        var periodIds = invoices.Select(invoice => invoice.BillingPeriodId).ToList();
        var periods = (await work.BillingPeriods.ListAsync(query => query.Where(item => periodIds.Contains(item.Id)), cancellationToken).ConfigureAwait(false)).ToDictionary(item => item.Id);
        var found = new List<Adjustment>();

        foreach (var invoice in invoices.Where(invoice => invoice.State == InvoiceState.Issued))
        {
            var rate = invoice.ExchangeRateId is { } id ? rates[id] : null;

            if (book.Price(periods[invoice.BillingPeriodId], usage, rate) is not { Calculation: { } now } priced
                || (priced.Plan!.Model == PricingModel.CostPlus && priced.Input!.UsageCost is null))
            {
                continue;
            }

            var charged = invoice.Items.Where(item => item.Kind != InvoiceLineKind.Tax && item.AdjustsPeriodId is null).Sum(item => item.Amount)
                + adjusted.GetValueOrDefault(invoice.BillingPeriodId);

            if (now.Net != charged)
            {
                found.Add(new Adjustment(invoice.BillingPeriodId, $"Adjustment to invoice {invoice.Number}, {InvoiceWording.Period(new BillingRange(invoice.StartsOn, invoice.EndsOn))}", now.Net - charged));
            }
        }

        if (adjusted.GetValueOrDefault(period.Id) is not 0m and var already)
        {
            found.Add(new Adjustment(period.Id, "Less adjustments for this period on a later invoice", -already));
        }

        return found;
    }

    private static List<InvoiceItem> Items(InvoiceCalculation? calculation, PricedPeriod priced, List<Adjustment> adjustments)
    {
        var items = new List<InvoiceItem>();
        var next = 0;

        foreach (var line in calculation?.Lines ?? [])
        {
            var adjustment = line.Kind == InvoiceLineKind.Adjustment ? adjustments[next++] : null;
            var words = adjustment is null ? InvoiceWording.Describe(line, priced) : null;

            items.Add(new InvoiceItem
            {
                Position = items.Count + 1,
                Kind = line.Kind,
                Description = words?.Description ?? adjustment!.Description,
                Quantity = words?.Quantity,
                UnitPrice = words?.UnitPrice,
                Amount = line.Amount,
                AdjustsPeriodId = adjustment?.PeriodId
            });
        }

        return items;
    }

    private sealed record Adjustment(Guid PeriodId, string Description, decimal Amount);
}
