using LE.Application.Features.ControlPlane.Billing.Contracts;
using LE.Application.Features.ControlPlane.Billing.Queries;
using LE.Domain.Features.ControlPlane.Billing.Entities;
using LE.Domain.Features.ControlPlane.Billing.Enums;
using LE.Domain.Features.ControlPlane.Contracts;
using LE.SharedKernel.Dtos.Common;
using LE.SharedKernel.Features.ControlPlane.Billing.Dtos;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace LE.Infrastructure.Features.ControlPlane.Billing.QueryHandlers;

internal sealed class InvoiceQueryHandler(IControlPlaneUnitOfWork work, ITaxInvoiceProvider tax) :
    IRequestHandler<GetInvoicesQuery, AppResponse<BillingPage<InvoiceResponse>>>,
    IRequestHandler<GetInvoiceQuery, AppResponse<InvoiceDetailResponse>>,
    IRequestHandler<GetInvoicePdfQuery, AppResponse<InvoicePdfResponse>>
{
    private const string NoInvoice = "The invoice was not found.";

    public async Task<AppResponse<BillingPage<InvoiceResponse>>> Handle(GetInvoicesQuery request, CancellationToken cancellationToken)
    {
        InvoiceState? state = null;

        if (!string.IsNullOrWhiteSpace(request.State))
        {
            if (!Enum.TryParse<InvoiceState>(request.State, out var parsed) || !Enum.IsDefined(parsed))
            {
                return AppResponses.Failure<BillingPage<InvoiceResponse>>("Choose an invoice status from the list.");
            }

            state = parsed;
        }

        IQueryable<Invoice> Filter(IQueryable<Invoice> query)
        {
            var filtered = query.Where(invoice => (state == null || invoice.State == state) && (request.AccountId == null || invoice.BillingAccountId == request.AccountId));
            return string.IsNullOrWhiteSpace(request.Search) ? filtered : work.Invoices.WhereAnyContains(filtered, request.Search, invoice => invoice.Number, invoice => invoice.ClientName);
        }

        var total = await work.Invoices.CountAsync(Filter, cancellationToken).ConfigureAwait(false);
        var page = ListPaging.Resolve(request.Page, request.PageSize, total);
        var invoices = await work.Invoices.ListAsync(query => Filter(query).OrderByDescending(invoice => invoice.CreatedAt).ThenByDescending(invoice => invoice.Id).Skip(page.Skip).Take(page.PageSize),
            cancellationToken).ConfigureAwait(false);

        var emails = await EmailsAsync([.. invoices.Select(invoice => invoice.Id)], cancellationToken).ConfigureAwait(false);
        return AppResponses.Success(new BillingPage<InvoiceResponse>([.. invoices.Select(invoice => Map(invoice, emails[invoice.Id]))], total, page.Page, page.PageSize));
    }

    public async Task<AppResponse<InvoiceDetailResponse>> Handle(GetInvoiceQuery request, CancellationToken cancellationToken)
    {
        var invoice = (await work.Invoices.ListAsync(query => query.Include(item => item.Items).Where(item => item.Id == request.InvoiceId), cancellationToken).ConfigureAwait(false)).SingleOrDefault();

        if (invoice is null)
        {
            return AppResponses.NotFound<InvoiceDetailResponse>(NoInvoice);
        }

        var related = await work.Invoices.FirstOrDefaultAsync(item => item.Id == invoice.CreditsInvoiceId || item.CreditsInvoiceId == invoice.Id, cancellationToken).ConfigureAwait(false);
        var emails = (await EmailsAsync([invoice.Id], cancellationToken).ConfigureAwait(false))[invoice.Id].ToList();

        return AppResponses.Success(new InvoiceDetailResponse(Map(invoice, emails), invoice.ClientTaxPin, invoice.Workspaces, invoice.PlanName, invoice.Scripts, invoice.TaxReference, related?.Number,
            [.. invoice.Items.OrderBy(item => item.Position).Select(item => new InvoiceLineResponse(item.Kind.ToString(), item.Description, item.Quantity, item.UnitPrice, item.Amount))],
            invoice.Net, invoice.Tax, invoice.HoldReasons, invoice.State == InvoiceState.Draft ? invoice.ApprovalProblem : null, tax.NeedsReference,
            [.. emails.OrderByDescending(email => email.CreatedAt).ThenBy(email => email.Recipient, StringComparer.Ordinal)
                .Select(email => new InvoiceDeliveryResponse(email.Recipient, email.State.ToString(), email.Attempts, email.CreatedAt, email.SentAt))],
            invoice.CalculatedAt, Convert.ToBase64String(invoice.RowVersion)));
    }

    public async Task<AppResponse<InvoicePdfResponse>> Handle(GetInvoicePdfQuery request, CancellationToken cancellationToken)
    {
        var invoice = await work.Invoices.FirstOrDefaultAsync(item => item.Id == request.InvoiceId, cancellationToken).ConfigureAwait(false);
        var file = await work.InvoiceFiles.FirstOrDefaultAsync(item => item.InvoiceId == request.InvoiceId, cancellationToken).ConfigureAwait(false);

        if (invoice?.Number is null || file is null)
        {
            return AppResponses.NotFound<InvoicePdfResponse>("The PDF is made when the invoice is issued.");
        }

        return file.IsIntact
            ? AppResponses.Success(new InvoicePdfResponse($"{invoice.Number}.pdf", file.Content))
            : AppResponses.Failure<InvoicePdfResponse>("The stored PDF does not match its checksum. Restore it from a backup.");
    }

    private async Task<ILookup<Guid, InvoiceDelivery>> EmailsAsync(List<Guid> invoiceIds, CancellationToken cancellationToken)
    {
        return (await work.InvoiceDeliveries.ListAsync(query => query.Where(delivery => invoiceIds.Contains(delivery.InvoiceId)), cancellationToken).ConfigureAwait(false))
            .ToLookup(delivery => delivery.InvoiceId);
    }

    /// <summary>The email state is the newest one of each address, and the worst of those.</summary>
    private static InvoiceResponse Map(Invoice invoice, IEnumerable<InvoiceDelivery> emails)
    {
        var newest = emails.GroupBy(email => email.Recipient, StringComparer.OrdinalIgnoreCase).Select(group => group.MaxBy(email => email.CreatedAt)!.State).ToList();
        InvoiceDeliveryState? email = newest.Count == 0 ? null
            : newest.Contains(InvoiceDeliveryState.Failed) ? InvoiceDeliveryState.Failed
            : newest.Contains(InvoiceDeliveryState.Pending) ? InvoiceDeliveryState.Pending
            : InvoiceDeliveryState.Sent;

        return new InvoiceResponse(invoice.Id, invoice.Kind.ToString(), invoice.State.ToString(), invoice.Number, invoice.BillingAccountId, invoice.ClientName, invoice.StartsOn, invoice.EndsOn,
            invoice.Currency, invoice.Total, invoice.IssuedOn, invoice.DueOn, invoice.State == InvoiceState.Draft && invoice.HoldReasons.Count > 0, email?.ToString());
    }
}
