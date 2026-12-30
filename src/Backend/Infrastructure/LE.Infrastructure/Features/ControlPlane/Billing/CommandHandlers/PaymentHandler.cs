using LE.Application.Features.ControlPlane.Billing.Commands;
using LE.Domain.Features.ControlPlane.Billing;
using LE.Domain.Features.ControlPlane.Billing.Entities;
using LE.Domain.Features.ControlPlane.Billing.Enums;
using LE.Domain.Features.ControlPlane.Contracts;
using LE.Infrastructure.Features.ControlPlane.Billing.Invoices;
using LE.Infrastructure.Features.ControlPlane.Billing.Payments;
using LE.SharedKernel.Dtos.Common;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace LE.Infrastructure.Features.ControlPlane.Billing.CommandHandlers;

/// <summary>
/// Records, reverses and moves money. Each change reads the account before the figures it depends on, and saving gives the
/// account a new version. So two changes to one client at once cannot spend the same money twice.
/// </summary>
internal sealed class PaymentHandler(IControlPlaneUnitOfWork work, BillingWriter writer, PaymentBook book, StatementMaker statements) :
    IRequestHandler<RecordPaymentCommand, AppResponse<Guid>>,
    IRequestHandler<ReversePaymentCommand, AppResponse<bool>>,
    IRequestHandler<UseCreditCommand, AppResponse<bool>>,
    IRequestHandler<ReleasePaymentsCommand, AppResponse<bool>>,
    IRequestHandler<SendStatementCommand, AppResponse<bool>>
{
    private const string NoInvoice = "The invoice was not found.";

    public async Task<AppResponse<Guid>> Handle(RecordPaymentCommand command, CancellationToken cancellationToken)
    {
        var request = command.Request;
        var method = Enum.Parse<PaymentMethod>(request.Method);
        var today = BillingCalendar.DayOf(writer.Now);

        if (request.ReceivedOn > today)
        {
            return AppResponses.Failure<Guid>("The date cannot be in the future.");
        }

        if (request.Invoices.DistinctBy(row => row.InvoiceId).Count() != request.Invoices.Count)
        {
            return AppResponses.Failure<Guid>("List each invoice once.");
        }

        var covered = request.Invoices.Sum(row => row.Amount);

        if (covered > request.Amount)
        {
            return AppResponses.Failure<Guid>("The invoices take more than the amount received.");
        }

        if (method == PaymentMethod.TaxWithheld && covered != request.Amount)
        {
            return AppResponses.Failure<Guid>("Tax is withheld from an invoice, so share the whole amount between the invoices it was withheld from.");
        }

        var account = await work.BillingAccounts.FindByIdAsync(request.AccountId, cancellationToken).ConfigureAwait(false);

        if (account is null)
        {
            return AppResponses.NotFound<Guid>("The billing account was not found.");
        }

        var key = BillingPayment.KeyOf(request.Reference);
        var earlier = await work.BillingPayments.FirstOrDefaultAsync(item => item.Method == method && item.ReferenceKey == key && item.ReversesPaymentId == null && item.ReversedAt == null, cancellationToken)
            .ConfigureAwait(false);

        if (earlier is not null)
        {
            return AppResponses.Failure<Guid>($"This reference is already recorded, for {earlier.Currency} {InvoiceWording.Money(earlier.Amount)} on {BillingBook.Day(earlier.ReceivedOn)}.");
        }

        var ids = request.Invoices.Select(row => row.InvoiceId).ToList();
        var invoices = await InvoicesAsync(ids, cancellationToken).ConfigureAwait(false);
        var money = await book.MoneyAsync(ids, cancellationToken).ConfigureAwait(false);
        var payment = BillingPayment.Record(account, method, request.Reference, request.Amount, request.ReceivedOn, writer.ActorId, writer.Now);
        await work.BillingPayments.CreateAsync(payment, cancellationToken).ConfigureAwait(false);

        foreach (var row in request.Invoices)
        {
            if (!invoices.TryGetValue(row.InvoiceId, out var invoice) || invoice.BillingAccountId != account.Id)
            {
                return AppResponses.NotFound<Guid>(NoInvoice);
            }

            if (row.Amount > money[invoice.Id].Left(invoice))
            {
                return AppResponses.Failure<Guid>($"Only {invoice.Currency} {InvoiceWording.Money(money[invoice.Id].Left(invoice))} is left to pay on {invoice.Number ?? "this invoice"}. Leave the rest as credit.");
            }

            invoice.Settle(money[invoice.Id].Paid + row.Amount, money[invoice.Id].Credited);
            await book.AllocateAsync(payment.Id, invoice.Id, row.Amount, cancellationToken).ConfigureAwait(false);
        }

        var isTax = method == PaymentMethod.TaxWithheld;
        return await writer.SaveAsync(payment.Id, $"Recorded {payment.Currency} {InvoiceWording.Money(payment.Amount)}: {PaymentWording.Method(method)} {payment.Reference}.",
            isTax ? "The client withheld this tax." : "Received from the client.", cancellationToken, account).ConfigureAwait(false);
    }

    public async Task<AppResponse<bool>> Handle(ReversePaymentCommand command, CancellationToken cancellationToken)
    {
        var payment = await work.BillingPayments.FindByIdAsync(command.PaymentId, cancellationToken).ConfigureAwait(false);

        if (payment is null)
        {
            return AppResponses.NotFound<bool>("The payment was not found.");
        }

        if (payment.ReversesPaymentId is not null || payment.ReversedAt is not null)
        {
            return AppResponses.Failure<bool>("This entry is already reversed, or is itself a reversal.");
        }

        var account = (await work.BillingAccounts.FindByIdAsync(payment.BillingAccountId, cancellationToken).ConfigureAwait(false))!;
        var reversal = payment.Reverse(command.Request.Reason, BillingCalendar.DayOf(writer.Now), writer.ActorId, writer.Now);
        await work.BillingPayments.CreateAsync(reversal, cancellationToken).ConfigureAwait(false);

        // The opposite rows sit on the reversal, so each entry's own use of its money adds up.
        await TakeOffAsync(await AllocationsAsync(query => query.Where(row => row.PaymentId == payment.Id), cancellationToken).ConfigureAwait(false), _ => reversal.Id, cancellationToken).ConfigureAwait(false);

        return await writer.SaveAsync(true, $"Reversed {payment.Currency} {InvoiceWording.Money(payment.Amount)}: {PaymentWording.Method(payment.Method)} {payment.Reference}.", command.Request.Reason,
            cancellationToken, account).ConfigureAwait(false);
    }

    public async Task<AppResponse<bool>> Handle(UseCreditCommand command, CancellationToken cancellationToken)
    {
        if (await FindAsync(command.InvoiceId, cancellationToken).ConfigureAwait(false) is not var (invoice, account))
        {
            return AppResponses.NotFound<bool>(NoInvoice);
        }

        var used = await book.UseCreditAsync(invoice, cancellationToken).ConfigureAwait(false);

        return used == 0
            ? AppResponses.Failure<bool>("There is no credit to use, or nothing is left to pay on this invoice.")
            : await writer.SaveAsync(true, $"Paid {invoice.Currency} {InvoiceWording.Money(used)} of {invoice.Number} from credit.", command.Request.Reason, cancellationToken, account).ConfigureAwait(false);
    }

    public async Task<AppResponse<bool>> Handle(ReleasePaymentsCommand command, CancellationToken cancellationToken)
    {
        if (await FindAsync(command.InvoiceId, cancellationToken).ConfigureAwait(false) is not var (invoice, account))
        {
            return AppResponses.NotFound<bool>(NoInvoice);
        }

        // Rows of a reversed payment and its reversal cancel out on the invoice, but not each on its own, so they stay out.
        var rows = await AllocationsAsync(query => query.Where(row => row.InvoiceId == invoice.Id), cancellationToken).ConfigureAwait(false);
        var paymentIds = rows.Select(row => row.PaymentId).ToList();
        var counting = await work.BillingPayments.ListAsync(query => query.Where(payment => paymentIds.Contains(payment.Id) && payment.ReversesPaymentId == null && payment.ReversedAt == null)
            .Select(payment => payment.Id), cancellationToken).ConfigureAwait(false);

        var taken = await TakeOffAsync([.. rows.Where(row => counting.Contains(row.PaymentId))], paymentId => paymentId, cancellationToken).ConfigureAwait(false);

        return taken == 0
            ? AppResponses.Failure<bool>("No payment covers this invoice.")
            : await writer.SaveAsync(true, $"Took {invoice.Currency} {InvoiceWording.Money(taken)} off {invoice.Number} and kept it as credit.", command.Request.Reason, cancellationToken, account)
                .ConfigureAwait(false);
    }

    public async Task<AppResponse<bool>> Handle(SendStatementCommand command, CancellationToken cancellationToken)
    {
        var days = new BillingRange(command.Request.StartsOn, command.Request.EndsOn);
        var account = await work.BillingAccounts.FindByIdAsync(command.AccountId, cancellationToken).ConfigureAwait(false);
        var made = await statements.MakeAsync(command.AccountId, days, cancellationToken).ConfigureAwait(false);

        if (account is null || !made.IsSuccess)
        {
            return account is null ? AppResponses.NotFound<bool>("The billing account was not found.") : AppResponses.Failure<bool>(made.Message ?? "The statement could not be made.");
        }

        var statement = BillingStatement.Create(account.Id, days, made.Data!, writer.ActorId, writer.Now);
        await work.BillingStatements.CreateAsync(statement, cancellationToken).ConfigureAwait(false);

        foreach (var email in account.BillingEmails)
        {
            await work.InvoiceDeliveries.CreateAsync(InvoiceDelivery.ForStatement(statement.Id, email, writer.Now), cancellationToken).ConfigureAwait(false);
        }

        return await writer.SaveAsync(true, $"Sent a statement for {InvoiceWording.Period(days)}.", "Asked for by staff.", cancellationToken, account).ConfigureAwait(false);
    }

    /// <summary>Takes amounts off their invoices with opposite rows, and returns how much that was.</summary>
    private async Task<decimal> TakeOffAsync(List<(Guid PaymentId, Guid InvoiceId, decimal Amount)> rows, Func<Guid, Guid> entry, CancellationToken cancellationToken)
    {
        var invoices = await InvoicesAsync([.. rows.Select(row => row.InvoiceId)], cancellationToken).ConfigureAwait(false);
        var money = await book.MoneyAsync(invoices.Keys, cancellationToken).ConfigureAwait(false);

        foreach (var row in rows)
        {
            await book.AllocateAsync(entry(row.PaymentId), row.InvoiceId, -row.Amount, cancellationToken).ConfigureAwait(false);
        }

        foreach (var group in rows.GroupBy(row => row.InvoiceId))
        {
            invoices[group.Key].Settle(money[group.Key].Paid - group.Sum(row => row.Amount), money[group.Key].Credited);
        }

        return rows.Sum(row => row.Amount);
    }

    private async Task<List<(Guid PaymentId, Guid InvoiceId, decimal Amount)>> AllocationsAsync(Func<IQueryable<PaymentAllocation>, IQueryable<PaymentAllocation>> filter, CancellationToken cancellationToken)
    {
        var rows = await work.PaymentAllocations.ListAsync(query => filter(query).GroupBy(row => new { row.PaymentId, row.InvoiceId })
            .Select(group => new { group.Key.PaymentId, group.Key.InvoiceId, Amount = group.Sum(row => row.Amount) }).Where(row => row.Amount != 0), cancellationToken).ConfigureAwait(false);

        return [.. rows.Select(row => (row.PaymentId, row.InvoiceId, row.Amount))];
    }

    private async Task<Dictionary<Guid, Invoice>> InvoicesAsync(List<Guid> ids, CancellationToken cancellationToken)
    {
        return (await work.Invoices.ListAsync(query => query.AsTracking().Where(invoice => ids.Contains(invoice.Id)), cancellationToken).ConfigureAwait(false)).ToDictionary(invoice => invoice.Id);
    }

    private async Task<(Invoice Invoice, BillingAccount Account)?> FindAsync(Guid id, CancellationToken cancellationToken)
    {
        var invoice = (await InvoicesAsync([id], cancellationToken).ConfigureAwait(false)).GetValueOrDefault(id);
        return invoice is null ? null : (invoice, (await work.BillingAccounts.FindByIdAsync(invoice.BillingAccountId, cancellationToken).ConfigureAwait(false))!);
    }
}
