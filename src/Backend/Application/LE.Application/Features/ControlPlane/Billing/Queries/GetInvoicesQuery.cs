using LE.Application.Contracts.Interfaces.Common;
using LE.SharedKernel.Dtos.Common;
using LE.SharedKernel.Features.ControlPlane.Billing.Dtos;
using MediatR;

namespace LE.Application.Features.ControlPlane.Billing.Queries;

public sealed record GetInvoicesQuery(string? Search, string? State, Guid? AccountId, int Page = 1, int PageSize = ListPaging.DefaultPageSize)
    : IRequest<AppResponse<BillingPage<InvoiceResponse>>>, IUncachedQuery
{
    string IUncachedQuery.CacheBypassReason => "Invoices change state while staff work on them, so they must not be served stale.";
}
