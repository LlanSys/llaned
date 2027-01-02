using LE.Application.Features.ControlPlane.Billing.Contracts;
using LE.Domain.Features.ControlPlane.Billing;
using LE.Domain.Features.ControlPlane.Billing.Enums;
using LE.Domain.Features.ControlPlane.Contracts;
using LE.Infrastructure.Configuration;
using LE.SharedKernel.Dtos.Common;
using Microsoft.Extensions.Options;

namespace LE.Infrastructure.Features.ControlPlane.Billing.Payments;

/// <summary>Makes a client's statement: every invoice, credit note and payment between two days, with the balance before and after.</summary>
internal sealed class StatementMaker(IControlPlaneUnitOfWork work, PaymentBook book, ITaxInvoiceProvider tax, IOptions<BillingSettings> settings, TimeProvider clock)
{
    private const int LongestYears = 3;

    public async Task<AppResponse<byte[]>> MakeAsync(Guid accountId, BillingRange days, CancellationToken cancellationToken)
    {
        var today = BillingCalendar.DayOf(clock.GetUtcNow());

        if (days.Start > days.End || days.End > today || days.End >= days.Start.AddYears(LongestYears))
        {
            return AppResponses.Failure<byte[]>("Choose a first and last day, up to today and at most three years apart.");
        }

        if (!settings.Value.Seller.IsComplete)
        {
            return AppResponses.Failure<byte[]>("The seller's name and address are not set up (Billing:Seller), so a statement cannot be made yet.");
        }

        var account = await work.BillingAccounts.FirstOrDefaultAsync(item => item.Id == accountId, cancellationToken).ConfigureAwait(false);

        if (account is null)
        {
            return AppResponses.NotFound<byte[]>("The billing account was not found.");
        }

        var documents = await work.Invoices.ListAsync(query => query.Where(invoice => invoice.BillingAccountId == accountId && invoice.IssuedOn != null && invoice.IssuedOn <= days.End), cancellationToken).ConfigureAwait(false);
        var payments = await work.BillingPayments.ListAsync(query => query.Where(payment => payment.BillingAccountId == accountId && payment.ReceivedOn <= days.End), cancellationToken).ConfigureAwait(false);

        var rows = documents.Select(item => new StatementRow(item.IssuedOn!.Value, item.IssuedAt!.Value, $"{(item.Kind == InvoiceKind.CreditNote ? "Credit note" : "Invoice")} {item.Number}", item.Total))
            .Concat(payments.Select(item => new StatementRow(item.ReceivedOn, item.CreatedAt,
                $"{(item.ReversesPaymentId is null ? string.Empty : "Reversed: ")}{PaymentWording.Method(item.Method)} {item.Reference}", -item.Amount)))
            .OrderBy(row => row.Day).ThenBy(row => row.RecordedAt).ThenBy(row => row.Description, StringComparer.Ordinal)
            .ToLookup(row => row.Day < days.Start);

        var figures = new StatementFigures(account, days, today, rows[true].Sum(row => row.Amount), [.. rows[false]], await book.OpenInvoicesAsync(accountId, cancellationToken).ConfigureAwait(false));
        return AppResponses.Success(StatementPdf.Render(figures, settings.Value.Seller, tax.IsReal));
    }

    public static string FileName(BillingRange days)
    {
        return string.Create(System.Globalization.CultureInfo.InvariantCulture, $"statement-{days.Start:yyyy-MM-dd}-to-{days.End:yyyy-MM-dd}.pdf");
    }
}
