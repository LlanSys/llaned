using LE.Domain.Features.ControlPlane.Billing.Entities;
using LE.Domain.Features.ControlPlane.Billing.Enums;
using LE.Domain.Features.ControlPlane.Contracts;
using Microsoft.EntityFrameworkCore;

namespace LE.Infrastructure.Features.ControlPlane.Billing.Payments;

/// <summary>
/// What each invoice and payment has been used for, always added up from the entries. To change any of it, read the billing
/// account first and save it with <see cref="BillingWriter"/>: its version then refuses figures that someone else changed.
/// </summary>
internal sealed class PaymentBook(IControlPlaneUnitOfWork work, BillingWriter writer)
{
    public async Task<Dictionary<Guid, InvoiceMoney>> MoneyAsync(IReadOnlyCollection<Guid> invoiceIds, CancellationToken cancellationToken)
    {
        var paid = (await work.PaymentAllocations.ListAsync(query => query.Where(row => invoiceIds.Contains(row.InvoiceId)).GroupBy(row => row.InvoiceId)
            .Select(group => new { Id = group.Key, Amount = group.Sum(row => row.Amount) }), cancellationToken).ConfigureAwait(false)).ToDictionary(row => row.Id, row => row.Amount);

        var credited = (await work.Invoices.ListAsync(query => query.Where(note => note.CreditsInvoiceId != null && invoiceIds.Contains(note.CreditsInvoiceId.Value)).GroupBy(note => note.CreditsInvoiceId!.Value)
            .Select(group => new { Id = group.Key, Amount = -group.Sum(note => note.Total) }), cancellationToken).ConfigureAwait(false)).ToDictionary(row => row.Id, row => row.Amount);

        return invoiceIds.Distinct().ToDictionary(id => id, id => new InvoiceMoney(paid.GetValueOrDefault(id), credited.GetValueOrDefault(id)));
    }

    public async Task<InvoiceMoney> MoneyAsync(Guid invoiceId, CancellationToken cancellationToken)
    {
        return (await MoneyAsync([invoiceId], cancellationToken).ConfigureAwait(false))[invoiceId];
    }

    /// <summary>How much of each payment covers invoices now.</summary>
    public async Task<Dictionary<Guid, decimal>> UsedAsync(IReadOnlyCollection<Guid> paymentIds, CancellationToken cancellationToken)
    {
        return (await work.PaymentAllocations.ListAsync(query => query.Where(row => paymentIds.Contains(row.PaymentId)).GroupBy(row => row.PaymentId)
            .Select(group => new { Id = group.Key, Amount = group.Sum(row => row.Amount) }), cancellationToken).ConfigureAwait(false)).ToDictionary(row => row.Id, row => row.Amount);
    }

    /// <summary>The payments that still have something unused, oldest first.</summary>
    public async Task<List<(BillingPayment Payment, decimal Left)>> CreditAsync(Guid accountId, CancellationToken cancellationToken)
    {
        var payments = await work.BillingPayments.ListAsync(query => query
            .Where(payment => payment.BillingAccountId == accountId && payment.ReversesPaymentId == null && payment.ReversedAt == null)
            .OrderBy(payment => payment.ReceivedOn).ThenBy(payment => payment.CreatedAt).ThenBy(payment => payment.Id), cancellationToken).ConfigureAwait(false);

        var used = await UsedAsync([.. payments.Select(payment => payment.Id)], cancellationToken).ConfigureAwait(false);

        return [.. payments.Select(payment => (payment, payment.Amount - used.GetValueOrDefault(payment.Id))).Where(item => item.Item2 > 0)];
    }

    /// <summary>Pays an invoice from the client's credit and returns how much was used.</summary>
    public async Task<decimal> UseCreditAsync(Invoice invoice, CancellationToken cancellationToken)
    {
        var money = await MoneyAsync(invoice.Id, cancellationToken).ConfigureAwait(false);
        var wanted = money.Left(invoice);
        var used = 0m;

        foreach (var (payment, left) in wanted > 0 ? await CreditAsync(invoice.BillingAccountId, cancellationToken).ConfigureAwait(false) : [])
        {
            var amount = Math.Min(left, wanted - used);

            if (amount <= 0)
            {
                break;
            }

            await AllocateAsync(payment.Id, invoice.Id, amount, cancellationToken).ConfigureAwait(false);
            used += amount;
        }

        if (used > 0)
        {
            invoice.Settle(money.Paid + used, money.Credited);
        }

        return used;
    }

    public Task AllocateAsync(Guid paymentId, Guid invoiceId, decimal amount, CancellationToken cancellationToken)
    {
        return work.PaymentAllocations.CreateAsync(new PaymentAllocation { PaymentId = paymentId, InvoiceId = invoiceId, Amount = amount, CreatedAt = writer.Now, CreatedBy = writer.ActorId }, cancellationToken);
    }

    /// <summary>What the client owes on issued invoices, oldest due first.</summary>
    public async Task<List<(Invoice Invoice, decimal Left)>> OpenInvoicesAsync(Guid accountId, CancellationToken cancellationToken)
    {
        var invoices = await work.Invoices.ListAsync(query => query
            .Where(invoice => invoice.BillingAccountId == accountId && invoice.Kind == InvoiceKind.Invoice && (invoice.State == InvoiceState.Issued || invoice.State == InvoiceState.PartlyPaid))
            .OrderBy(invoice => invoice.DueOn).ThenBy(invoice => invoice.Number), cancellationToken).ConfigureAwait(false);

        var money = await MoneyAsync([.. invoices.Select(invoice => invoice.Id)], cancellationToken).ConfigureAwait(false);

        return [.. invoices.Select(invoice => (invoice, money[invoice.Id].Left(invoice))).Where(item => item.Item2 > 0)];
    }
}
