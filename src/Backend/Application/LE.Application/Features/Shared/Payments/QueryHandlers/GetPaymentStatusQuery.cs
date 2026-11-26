using LE.Application.Contracts.Interfaces.Common;
using LE.Application.Utilities;
using LE.SharedKernel.Dtos.Common;
using LE.SharedKernel.Features.Shared.Payments.Dtos;
using MediatR;

namespace LE.Application.Features.Shared.Payments.QueryHandlers;

public sealed record GetPaymentStatusQuery(string Provider, string PaymentReference)
    : IRequest<AppResponse<PaymentStatusResponse>>, ICachableRequest
{
    public string CacheGroup => "payments";

    public string Discriminator => CacheKeys.Entity(Provider, PaymentReference);

    public string? CacheUserId => null;

    public bool IsVersioned => false;

    public bool BypassCache => true;
}
