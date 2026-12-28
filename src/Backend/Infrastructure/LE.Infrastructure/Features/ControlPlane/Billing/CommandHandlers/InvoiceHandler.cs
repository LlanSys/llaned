using LE.Application.Features.ControlPlane.Billing.Commands;
using LE.Application.Features.ControlPlane.Billing.Contracts;
using LE.Domain.Features.ControlPlane.Billing.Entities;
using LE.Domain.Features.ControlPlane.Billing.Enums;
using LE.Domain.Features.ControlPlane.Contracts;
using LE.Infrastructure.Features.ControlPlane.Billing.Invoices;
using LE.SharedKernel.Dtos.Common;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace LE.Infrastructure.Features.ControlPlane.Billing.CommandHandlers;

/// <summary>What staff do with invoices. The arithmetic is in <see cref="InvoiceDrafter"/> and the numbering in <see cref="InvoiceIssuer"/>.</summary>
internal sealed class InvoiceHandler(IControlPlaneUnitOfWork work, BillingWriter writer, InvoiceDrafter drafter, InvoiceIssuer issuer, ITaxInvoiceProvider tax) :
    IRequestHandler<CreateInvoiceCommand, AppResponse<Guid>>,
    IRequestHandler<RecalculateInvoiceCommand, AppResponse<bool>>,
    IRequestHandler<ApproveInvoiceCommand, AppResponse<string>>,
    IRequestHandler<DiscardInvoiceCommand, AppResponse<bool>>,
    IRequestHandler<IssueInvoiceCommand, AppResponse<string>>,
    IRequestHandler<CreditInvoiceCommand, AppResponse<string>>,
    IRequestHandler<SendInvoiceCommand, AppResponse<bool>>
{
    private const string NoInvoice = "The invoice was not found.";
    private const string StaffIssued = "Issued by staff.";

    public Task<AppResponse<Guid>> Handle(CreateInvoiceCommand command, CancellationToken cancellationToken)
    {
        return drafter.CreateAsync(command.PeriodId, command.Request.Reason, cancellationToken);
    }

    public async Task<AppResponse<bool>> Handle(RecalculateInvoiceCommand command, CancellationToken cancellationToken)
    {
        if (await FindAsync(command.InvoiceId, cancellationToken).ConfigureAwait(false) is not var (invoice, account, period))
        {
            return AppResponses.NotFound<bool>(NoInvoice);
        }

        if (invoice.State != InvoiceState.Draft)
        {
            return AppResponses.Failure<bool>("Only a draft can be calculated again.");
        }

        var before = invoice.Total;
        invoice.Recalculate(await drafter.CalculateAsync(period, cancellationToken).ConfigureAwait(false), writer.Now);
        return await writer.SaveAsync(true, $"Calculated the draft for {InvoiceWording.Period(period.Range)} again: from {InvoiceWording.Money(before)} to {InvoiceWording.Money(invoice.Total)}.",
            "Rates, tax codes or usage changed.", cancellationToken, account).ConfigureAwait(false);
    }

    public async Task<AppResponse<string>> Handle(ApproveInvoiceCommand command, CancellationToken cancellationToken)
    {
        if (await FindAsync(command.InvoiceId, cancellationToken).ConfigureAwait(false) is not var (invoice, account, period))
        {
            return AppResponses.NotFound<string>(NoInvoice);
        }

        if (!string.Equals(Convert.ToBase64String(invoice.RowVersion), command.Request.Version, StringComparison.Ordinal))
        {
            return AppResponses.Failure<string>("This invoice changed after you opened it. Reload and check it again.");
        }

        if (invoice.ApprovalProblem is { } problem)
        {
            return AppResponses.Failure<string>(problem);
        }

        invoice.Approve(writer.Now);
        var saved = await writer.SaveAsync(string.Empty, $"Approved the invoice for {InvoiceWording.Period(period.Range)}: {invoice.Currency} {InvoiceWording.Money(invoice.Total)}.",
            "Checked by staff.", cancellationToken, account).ConfigureAwait(false);

        return !saved.IsSuccess || tax.NeedsReference ? saved : await issuer.IssueAsync(invoice.Id, null, StaffIssued, cancellationToken).ConfigureAwait(false);
    }

    public async Task<AppResponse<bool>> Handle(DiscardInvoiceCommand command, CancellationToken cancellationToken)
    {
        if (await FindAsync(command.InvoiceId, cancellationToken).ConfigureAwait(false) is not var (invoice, account, period))
        {
            return AppResponses.NotFound<bool>(NoInvoice);
        }

        if (invoice.State is not (InvoiceState.Draft or InvoiceState.Approved))
        {
            return AppResponses.Failure<bool>("An issued invoice cannot be discarded. Credit it instead.");
        }

        invoice.Discard();
        period.Reopen();
        return await writer.SaveAsync(true, $"Discarded the invoice for {InvoiceWording.Period(period.Range)}.", command.Request.Reason, cancellationToken, account).ConfigureAwait(false);
    }

    public Task<AppResponse<string>> Handle(IssueInvoiceCommand command, CancellationToken cancellationToken)
    {
        return issuer.IssueAsync(command.InvoiceId, command.Request.TaxReference, StaffIssued, cancellationToken);
    }

    public Task<AppResponse<string>> Handle(CreditInvoiceCommand command, CancellationToken cancellationToken)
    {
        return issuer.CreditAsync(command.InvoiceId, command.Request.TaxReference, command.Request.Reason, cancellationToken);
    }

    public async Task<AppResponse<bool>> Handle(SendInvoiceCommand command, CancellationToken cancellationToken)
    {
        if (await FindAsync(command.InvoiceId, cancellationToken).ConfigureAwait(false) is not var (invoice, account, _))
        {
            return AppResponses.NotFound<bool>(NoInvoice);
        }

        if (invoice.Number is null)
        {
            return AppResponses.Failure<bool>("Issue the invoice before sending it.");
        }

        var waiting = await work.InvoiceDeliveries.ListAsync(query => query
            .Where(delivery => delivery.InvoiceId == invoice.Id && delivery.State == InvoiceDeliveryState.Pending).Select(delivery => delivery.Recipient), cancellationToken).ConfigureAwait(false);

        var recipients = account.BillingEmails.Except(waiting, StringComparer.OrdinalIgnoreCase).ToList();

        if (recipients.Count == 0)
        {
            return AppResponses.Failure<bool>("Emails to these addresses are already waiting to be sent.");
        }

        foreach (var recipient in recipients)
        {
            await work.InvoiceDeliveries.CreateAsync(InvoiceDelivery.Create(invoice.Id, recipient, writer.Now), cancellationToken).ConfigureAwait(false);
        }

        return await writer.SaveAsync(true, $"Sent {invoice.Number} again.", "Asked for by staff.", cancellationToken, account).ConfigureAwait(false);
    }

    private async Task<(Invoice Invoice, BillingAccount Account, BillingPeriod Period)?> FindAsync(Guid id, CancellationToken cancellationToken)
    {
        var invoice = (await work.Invoices.ListAsync(query => query.AsTracking().Include(item => item.Items).Where(item => item.Id == id), cancellationToken).ConfigureAwait(false)).SingleOrDefault();

        if (invoice is null)
        {
            return null;
        }

        var account = await work.BillingAccounts.FindByIdAsync(invoice.BillingAccountId, cancellationToken).ConfigureAwait(false);
        var period = await work.BillingPeriods.FindByIdAsync(invoice.BillingPeriodId, cancellationToken).ConfigureAwait(false);
        return (invoice, account!, period!);
    }
}
