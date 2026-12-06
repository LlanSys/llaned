using LE.Application.Contracts.Interfaces.Common;
using LE.Application.Utilities;
using LE.SharedKernel.Dtos.Common;
using LE.SharedKernel.Features.Shared.Payments.Dtos;
using MediatR;

namespace LE.Application.Features.Shared.Payments.QueryHandlers;

public sealed record GetPaymentStatusQuery(string Provider, string PaymentReference)
    : IRequest<AppResponse<PaymentStatusResponse>>, IUncachedQuery
{
    string IUncachedQuery.CacheBypassReason => "Payment status is updated by provider callbacks and must be read live.";
}
