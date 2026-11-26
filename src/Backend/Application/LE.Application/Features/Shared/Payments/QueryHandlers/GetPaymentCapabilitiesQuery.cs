using LE.Application.Contracts.Interfaces.Common;
using LE.Application.Utilities;
using LE.SharedKernel.Dtos.Common;
using LE.SharedKernel.Features.Shared.Payments.Dtos;

using MediatR;

namespace LE.Application.Features.Shared.Payments.QueryHandlers;

public sealed record GetPaymentCapabilitiesQuery
    : IRequest<AppResponse<IReadOnlyCollection<PaymentProviderCapabilityResponse>>>, ICachableRequest
{
    public string CacheGroup => "payments";
    public string Discriminator => "capabilities";
    public string? CacheUserId => null;
    public bool IsVersioned => false;
    public bool BypassCache => true;
}
