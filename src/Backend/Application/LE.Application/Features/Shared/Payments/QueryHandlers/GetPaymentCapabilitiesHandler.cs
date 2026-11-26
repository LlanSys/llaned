using LE.Application.Features.Shared.Payments.Contracts.Interfaces;
using LE.SharedKernel.Dtos.Common;
using LE.SharedKernel.Features.Shared.Payments.Dtos;

using MediatR;

namespace LE.Application.Features.Shared.Payments.QueryHandlers;

internal sealed class GetPaymentCapabilitiesHandler(IPaymentProviderCatalog providerCatalog)
    : IRequestHandler<GetPaymentCapabilitiesQuery, AppResponse<IReadOnlyCollection<PaymentProviderCapabilityResponse>>>
{
    public Task<AppResponse<IReadOnlyCollection<PaymentProviderCapabilityResponse>>> Handle(
        GetPaymentCapabilitiesQuery request,
        CancellationToken cancellationToken)
    {
        return Task.FromResult(AppResponses.Success(providerCatalog.GetCapabilities()));
    }
}
