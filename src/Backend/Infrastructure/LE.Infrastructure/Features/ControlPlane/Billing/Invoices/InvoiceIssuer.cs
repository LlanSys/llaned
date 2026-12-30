using LE.Application.Features.ControlPlane.Billing.Contracts;
using LE.Domain.Features.ControlPlane.Billing;
using LE.Domain.Features.ControlPlane.Billing.Entities;
using LE.Domain.Features.ControlPlane.Billing.Enums;
using LE.Domain.Features.ControlPlane.Contracts;
using LE.Infrastructure.Configuration;
using LE.Infrastructure.Features.ControlPlane.Billing.Payments;
using LE.SharedKernel.Dtos.Common;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace LE.Infrastructure.Features.ControlPlane.Billing.Invoices;

/// <summary>
/// Gives an invoice or credit note its number and saves the number, the PDF, the emails to send and the history together. If
/// someone else took the number first nothing is saved, and it starts again with the next one, so no number is skipped.
/// </summary>
internal sealed class InvoiceIssuer(IServiceScopeFactory scopes, ITaxInvoiceProvider tax, IOptions<BillingSettings> settings)
{
    private const int Attempts = 10;
    private const string NoInvoice = "The invoice was not found.";

    public Task<AppResponse<string>> IssueAsync(Guid invoiceId, string? taxReference, string reason, CancellationToken cancellationToken)
    {
        return RepeatAsync(services => IssueOnceAsync(services, invoiceId, taxReference, reason, cancellationToken), cancellationToken);
    }

    /// <summary>
    /// Takes back what is left to pay. When that is the whole invoice, its period opens again, so staff can put the mistake
    /// right and invoice it anew. The credited balance of a partly paid invoice is not charged again.
    /// </summary>
    public Task<AppResponse<string>> CreditAsync(Guid invoiceId, string? taxReference, string reason, CancellationToken cancellationToken)
    {
        return RepeatAsync(services => CreditOnceAsync(services, invoiceId, taxReference, reason, cancellationToken), cancellationToken);
    }

    private async Task<AppResponse<string>?> IssueOnceAsync(IServiceProvider services, Guid invoiceId, string? taxReference, string reason, CancellationToken cancellationToken)
    {
        var work = services.GetRequiredService<IControlPlaneUnitOfWork>();
        var writer = services.GetRequiredService<BillingWriter>();
        var invoice = await FindAsync(work, invoiceId, cancellationToken).ConfigureAwait(false);

        if (invoice is null)
        {
            return AppResponses.NotFound<string>(NoInvoice);
        }

        if (invoice.State != InvoiceState.Approved)
        {
            return AppResponses.Failure<string>("Only an approved invoice can be issued.");
        }

        var (reference, problem) = await RegisterAsync(taxReference, cancellationToken).ConfigureAwait(false);

        if (problem is not null)
        {
            return problem;
        }

        var account = (await work.BillingAccounts.FindByIdAsync(invoice.BillingAccountId, cancellationToken).ConfigureAwait(false))!;
        var period = (await work.BillingPeriods.FindByIdAsync(invoice.BillingPeriodId, cancellationToken).ConfigureAwait(false))!;
        var client = await services.GetRequiredService<InvoiceDrafter>().ClientAsync(account, period.Range, cancellationToken).ConfigureAwait(false);
        var counter = await CounterAsync(work, InvoiceCounter.Invoices, cancellationToken).ConfigureAwait(false);

        invoice.Issue(counter.Next(settings.Value.InvoicePrefix), reference, client, BillingCalendar.DayOf(writer.Now), account.PaymentDays, writer.Now, writer.ActorId);
        period.Finish();
        var fromCredit = await services.GetRequiredService<PaymentBook>().UseCreditAsync(invoice, cancellationToken).ConfigureAwait(false);
        await FileAndSendAsync(work, invoice, null, fromCredit, account, writer.Now, cancellationToken).ConfigureAwait(false);

        return await SaveAsync(writer, invoice, $"Issued invoice {invoice.Number} for {invoice.Currency} {InvoiceWording.Money(invoice.Total)}{(fromCredit > 0 ? $", with {InvoiceWording.Money(fromCredit)} paid from credit" : string.Empty)}.", reason, account, cancellationToken)
            .ConfigureAwait(false);
    }

    private async Task<AppResponse<string>?> CreditOnceAsync(IServiceProvider services, Guid invoiceId, string? taxReference, string reason, CancellationToken cancellationToken)
    {
        var work = services.GetRequiredService<IControlPlaneUnitOfWork>();
        var writer = services.GetRequiredService<BillingWriter>();
        var invoice = await FindAsync(work, invoiceId, cancellationToken).ConfigureAwait(false);

        if (invoice is null)
        {
            return AppResponses.NotFound<string>(NoInvoice);
        }

        if (invoice is { State: InvoiceState.Paid, Kind: InvoiceKind.Invoice })
        {
            return AppResponses.Failure<string>("Nothing is left to pay on this invoice. Take its payments off first, then credit it.");
        }

        if (invoice is not { State: InvoiceState.Issued or InvoiceState.PartlyPaid, Kind: InvoiceKind.Invoice })
        {
            return AppResponses.Failure<string>("Only an issued invoice can be credited.");
        }

        var (reference, problem) = await RegisterAsync(taxReference, cancellationToken).ConfigureAwait(false);

        if (problem is not null)
        {
            return problem;
        }

        var account = (await work.BillingAccounts.FindByIdAsync(invoice.BillingAccountId, cancellationToken).ConfigureAwait(false))!;
        var period = (await work.BillingPeriods.FindByIdAsync(invoice.BillingPeriodId, cancellationToken).ConfigureAwait(false))!;
        var counter = await CounterAsync(work, InvoiceCounter.CreditNotes, cancellationToken).ConfigureAwait(false);
        var (paid, credited) = await services.GetRequiredService<PaymentBook>().MoneyAsync(invoice.Id, cancellationToken).ConfigureAwait(false);
        var note = invoice.Credit(counter.Next(settings.Value.CreditNotePrefix), reference, BillingCalendar.DayOf(writer.Now), writer.Now, writer.ActorId, paid, credited);

        if (invoice.State == InvoiceState.Credited)
        {
            period.Reopen();
        }

        await work.Invoices.CreateAsync(note, cancellationToken).ConfigureAwait(false);
        await FileAndSendAsync(work, note, invoice.Number, 0m, account, writer.Now, cancellationToken).ConfigureAwait(false);
        return await SaveAsync(writer, note, $"Credited {invoice.Currency} {InvoiceWording.Money(-note.Total)} of invoice {invoice.Number} with {note.Number}.", reason, account, cancellationToken).ConfigureAwait(false);
    }

    private async Task<AppResponse<string>> RepeatAsync(Func<IServiceProvider, Task<AppResponse<string>?>> attempt, CancellationToken cancellationToken)
    {
        if (!settings.Value.Seller.IsComplete)
        {
            return AppResponses.Failure<string>("The seller's name and address are not set up (Billing:Seller), so nothing can be issued yet.");
        }

        for (var count = 0; count < Attempts; count++)
        {
            var scope = scopes.CreateAsyncScope();
            await using var lifetime = scope.ConfigureAwait(false);

            if (await attempt(scope.ServiceProvider).ConfigureAwait(false) is { } answer)
            {
                return answer;
            }

            await Task.Delay(TimeSpan.FromMilliseconds(Random.Shared.Next(10, 80)), cancellationToken).ConfigureAwait(false);
        }

        return AppResponses.Failure<string>("Other invoices were being issued at the same time. Try again.");
    }

    /// <summary>Null when someone else's change got there first, so the caller starts again.</summary>
    private static async Task<AppResponse<string>?> SaveAsync(
        BillingWriter writer,
        Invoice document,
        string summary,
        string reason,
        BillingAccount account,
        CancellationToken cancellationToken)
    {
        return await writer.TrySaveAsync(summary, reason, cancellationToken, account).ConfigureAwait(false) ? AppResponses.Success<string>(document.Number!) : null;
    }

    private async Task<(string? Reference, AppResponse<string>? Problem)> RegisterAsync(string? taxReference, CancellationToken cancellationToken)
    {
        var registered = await tax.RegisterAsync(taxReference, cancellationToken).ConfigureAwait(false);
        return registered.IsSuccess ? (string.IsNullOrEmpty(registered.Data) ? null : registered.Data, null) : (null, registered);
    }

    private async Task FileAndSendAsync(
        IControlPlaneUnitOfWork work,
        Invoice document,
        string? creditedNumber,
        decimal fromCredit,
        BillingAccount account,
        DateTimeOffset now,
        CancellationToken cancellationToken)
    {
        var file = InvoicePdf.Render(document, settings.Value.Seller, creditedNumber, fromCredit, tax.IsReal);
        await work.InvoiceFiles.CreateAsync(InvoiceFile.Create(document.Id, file), cancellationToken).ConfigureAwait(false);

        foreach (var email in account.BillingEmails)
        {
            await work.InvoiceDeliveries.CreateAsync(InvoiceDelivery.Create(document.Id, email, now), cancellationToken).ConfigureAwait(false);
        }
    }

    private static async Task<Invoice?> FindAsync(IControlPlaneUnitOfWork work, Guid id, CancellationToken cancellationToken)
    {
        return (await work.Invoices.ListAsync(query => query.AsTracking().Include(invoice => invoice.Items).Where(invoice => invoice.Id == id), cancellationToken).ConfigureAwait(false))
            .SingleOrDefault();
    }

    private static async Task<InvoiceCounter> CounterAsync(IControlPlaneUnitOfWork work, string series, CancellationToken cancellationToken)
    {
        return (await work.InvoiceCounters.ListAsync(query => query.AsTracking().Where(counter => counter.Series == series), cancellationToken).ConfigureAwait(false)).Single();
    }
}
