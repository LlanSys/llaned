using LE.Application.Contracts.Interfaces.Common;
using LE.SharedKernel.Dtos.Common;
using LE.SharedKernel.Features.ControlPlane.Billing.Dtos;
using MediatR;

namespace LE.Application.Features.ControlPlane.Billing.Queries;

public sealed record GetPaymentsQuery(string? Search, Guid? AccountId, int Page = 1, int PageSize = ListPaging.DefaultPageSize)
    : IRequest<AppResponse<BillingPage<BillingPaymentResponse>>>, IUncachedQuery
{
    string IUncachedQuery.CacheBypassReason => "Balances change with every payment, so they must not be served stale.";
}
