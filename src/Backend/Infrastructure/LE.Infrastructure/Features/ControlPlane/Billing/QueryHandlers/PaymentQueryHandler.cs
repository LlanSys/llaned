using LE.Application.Features.ControlPlane.Billing.Queries;
using LE.Domain.Features.ControlPlane.Billing;
using LE.Domain.Features.ControlPlane.Billing.Entities;
using LE.Domain.Features.ControlPlane.Billing.Enums;
using LE.Domain.Features.ControlPlane.Contracts;
using LE.Domain.Features.IAM.Users.Entities;
using LE.Domain.Shared.Contracts.Common;
using LE.Infrastructure.Features.ControlPlane.Billing.Payments;
using LE.SharedKernel.Dtos.Common;
using LE.SharedKernel.Features.ControlPlane.Billing.Dtos;
using MediatR;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace LE.Infrastructure.Features.ControlPlane.Billing.QueryHandlers;

internal sealed class PaymentQueryHandler(IControlPlaneUnitOfWork work, PaymentBook book, StatementMaker statements, ICurrentActorProvider actor, UserManager<AppUser> users, TimeProvider clock) :
    IRequestHandler<GetPaymentsQuery, AppResponse<BillingPage<BillingPaymentResponse>>>,
    IRequestHandler<GetAccountBalanceQuery, AppResponse<AccountBalanceResponse>>,
    IRequestHandler<GetStatementPdfQuery, AppResponse<InvoicePdfResponse>>,
    IRequestHandler<GetSentStatementPdfQuery, AppResponse<InvoicePdfResponse>>
{
    private const int RecentStatements = 5;

    public async Task<AppResponse<BillingPage<BillingPaymentResponse>>> Handle(GetPaymentsQuery request, CancellationToken cancellationToken)
    {
        IQueryable<BillingPayment> Filter(IQueryable<BillingPayment> query)
        {
            var filtered = query.Where(payment => request.AccountId == null || payment.BillingAccountId == request.AccountId);
            return string.IsNullOrWhiteSpace(request.Search) ? filtered : work.BillingPayments.WhereAnyContains(filtered, request.Search, payment => payment.Reference, payment => payment.ReferenceKey);
        }

        var total = await work.BillingPayments.CountAsync(Filter, cancellationToken).ConfigureAwait(false);
        var page = ListPaging.Resolve(request.Page, request.PageSize, total);
        var payments = await work.BillingPayments.ListAsync(query => Filter(query).OrderByDescending(payment => payment.CreatedAt).ThenByDescending(payment => payment.Id).Skip(page.Skip).Take(page.PageSize),
            cancellationToken).ConfigureAwait(false);

        var ids = payments.Select(payment => payment.Id).ToList();
        var accountIds = payments.Select(payment => payment.BillingAccountId).Distinct().ToList();
        var names = (await work.BillingAccounts.ListAsync(query => query.Where(account => accountIds.Contains(account.Id)), cancellationToken).ConfigureAwait(false)).ToDictionary(account => account.Id, account => account.LegalName);
        var rows = await work.PaymentAllocations.ListAsync(query => query.Where(row => ids.Contains(row.PaymentId)).GroupBy(row => new { row.PaymentId, row.InvoiceId })
            .Select(group => new { group.Key.PaymentId, group.Key.InvoiceId, Amount = group.Sum(row => row.Amount) }).Where(row => row.Amount != 0), cancellationToken).ConfigureAwait(false);

        var invoiceIds = rows.Select(row => row.InvoiceId).Distinct().ToList();
        var numbers = (await work.Invoices.ListAsync(query => query.Where(invoice => invoiceIds.Contains(invoice.Id)).Select(invoice => new { invoice.Id, invoice.Number }), cancellationToken).ConfigureAwait(false))
            .ToDictionary(invoice => invoice.Id, invoice => invoice.Number!);

        var covers = rows.ToLookup(row => row.PaymentId);
        var staff = await StaffAsync([.. payments.Select(payment => payment.CreatedBy)], cancellationToken).ConfigureAwait(false);

        return AppResponses.Success(new BillingPage<BillingPaymentResponse>([.. payments.Select(payment => new BillingPaymentResponse(payment.Id, payment.BillingAccountId, names[payment.BillingAccountId],
            payment.Method.ToString(), payment.Reference, payment.Amount, payment.Currency, payment.ReceivedOn, [.. covers[payment.Id].Select(row => numbers[row.InvoiceId]).Order(StringComparer.Ordinal)],
            payment.ReversedAt is null && payment.ReversesPaymentId is null ? payment.Amount - covers[payment.Id].Sum(row => row.Amount) : 0m,
            payment.ReversesPaymentId is not null, payment.ReversedAt is not null, payment.Reason, payment.CreatedAt, staff.GetValueOrDefault(payment.CreatedBy, "Platform staff")))], total, page.Page, page.PageSize));
    }

    public async Task<AppResponse<AccountBalanceResponse>> Handle(GetAccountBalanceQuery request, CancellationToken cancellationToken)
    {
        var account = await work.BillingAccounts.FirstOrDefaultAsync(item => item.Id == request.AccountId, cancellationToken).ConfigureAwait(false);

        if (account is null)
        {
            return AppResponses.NotFound<AccountBalanceResponse>("The billing account was not found.");
        }

        var today = BillingCalendar.DayOf(clock.GetUtcNow());
        var open = (await book.OpenInvoicesAsync(account.Id, cancellationToken).ConfigureAwait(false))
            .ConvertAll(item => new OpenInvoiceResponse(item.Invoice.Id, item.Invoice.Number!, item.Invoice.DueOn!.Value, item.Invoice.Total, item.Left, item.Invoice.DueOn < today));

        var credit = await book.CreditAsync(account.Id, cancellationToken).ConfigureAwait(false);
        var sent = await work.BillingStatements.ListAsync(query => query.Where(item => item.BillingAccountId == account.Id).OrderByDescending(item => item.CreatedAt).ThenByDescending(item => item.Id).Take(RecentStatements)
            .Select(item => new { item.Id, item.StartsOn, item.EndsOn, item.CreatedAt }), cancellationToken).ConfigureAwait(false);

        var sentIds = sent.ConvertAll(item => (Guid?)item.Id);
        var emails = (await work.InvoiceDeliveries.ListAsync(query => query.Where(item => sentIds.Contains(item.StatementId)), cancellationToken).ConfigureAwait(false)).ToLookup(item => item.StatementId!.Value);
        var reader = actor.ActorId;
        var issued = await work.Invoices.AnyAsync(item => item.BillingAccountId == account.Id && item.Kind == InvoiceKind.CreditNote && item.IssuedBy == reader, cancellationToken).ConfigureAwait(false);

        return AppResponses.Success(new AccountBalanceResponse(account.Currency, open.Sum(item => item.LeftToPay), open.Where(item => item.IsOverdue).Sum(item => item.LeftToPay), credit.Sum(item => item.Left), open,
            [.. sent.Select(item => new BillingStatementResponse(item.Id, item.StartsOn, item.EndsOn, item.CreatedAt, InvoiceQueryHandler.EmailState(emails[item.Id])?.ToString()))], issued));
    }

    public async Task<AppResponse<InvoicePdfResponse>> Handle(GetStatementPdfQuery request, CancellationToken cancellationToken)
    {
        var days = new BillingRange(request.StartsOn, request.EndsOn);
        var made = await statements.MakeAsync(request.AccountId, days, cancellationToken).ConfigureAwait(false);
        return made.IsSuccess ? AppResponses.Success(new InvoicePdfResponse(StatementMaker.FileName(days), made.Data!)) : AppResponses.Failure<InvoicePdfResponse>(made.Message ?? "The statement could not be made.");
    }

    public async Task<AppResponse<InvoicePdfResponse>> Handle(GetSentStatementPdfQuery request, CancellationToken cancellationToken)
    {
        var statement = await work.BillingStatements.FirstOrDefaultAsync(item => item.Id == request.StatementId && item.BillingAccountId == request.AccountId, cancellationToken).ConfigureAwait(false);

        if (statement is null)
        {
            return AppResponses.NotFound<InvoicePdfResponse>("The statement was not found.");
        }

        return statement.IsIntact
            ? AppResponses.Success(new InvoicePdfResponse(StatementMaker.FileName(new BillingRange(statement.StartsOn, statement.EndsOn)), statement.Content))
            : AppResponses.Failure<InvoicePdfResponse>("The stored PDF does not match its checksum. Restore it from a backup.");
    }

    private async Task<Dictionary<string, string>> StaffAsync(IEnumerable<string> ids, CancellationToken cancellationToken)
    {
        var found = new Dictionary<string, string>(StringComparer.Ordinal);

        foreach (var id in ids.Distinct(StringComparer.Ordinal))
        {
            cancellationToken.ThrowIfCancellationRequested();

            if (await users.FindByIdAsync(id).ConfigureAwait(false) is { } user)
            {
                found[id] = $"{user.FirstName} {user.LastName}".Trim();
            }
        }

        return found;
    }
}
