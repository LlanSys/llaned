using LE.Application.Contracts.Interfaces.Common;
using LE.SharedKernel.Dtos.Common;
using LE.SharedKernel.Features.ControlPlane.Billing.Dtos;
using MediatR;

namespace LE.Application.Features.ControlPlane.Billing.Queries;

public sealed record GetPricePlansQuery(bool ShowMargins, string? Search = null, int Page = 1, int PageSize = ListPaging.DefaultPageSize)
    : IRequest<AppResponse<BillingPage<PricePlanResponse>>>, IUncachedQuery
{
    string IUncachedQuery.CacheBypassReason => "Billing figures change with every graded script and staff entry, so they must not be served stale.";
}
