using LE.SharedKernel.Features.Shared.Payments.Dtos;

namespace LE.Application.Features.Shared.Payments.Contracts.Interfaces;

public interface IPaymentProviderCatalog
{
    IReadOnlyCollection<PaymentProviderCapabilityResponse> GetCapabilities();
}
