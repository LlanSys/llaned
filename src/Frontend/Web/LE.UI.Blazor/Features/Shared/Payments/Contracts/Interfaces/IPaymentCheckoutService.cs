using LE.SharedKernel.Dtos.Common;
using LE.SharedKernel.Features.Shared.Payments.Dtos;

namespace LE.UI.Blazor.Features.Shared.Payments.Contracts.Interfaces;

public interface IPaymentCheckoutService
{
    Task<AppResponse<PaymentInitiationResponse>> CreateCheckoutAsync(
        PaymentInitiationRequest request,
        CancellationToken cancellationToken = default);

    Task<AppResponse<PaymentStatusResponse>> GetStatusAsync(
        string provider,
        string paymentReference,
        CancellationToken cancellationToken = default);

    Task<AppResponse<IReadOnlyCollection<PaymentProviderCapabilityResponse>>> GetCapabilitiesAsync(
        CancellationToken cancellationToken = default);

    Task<AppResponse<PagedResponse<PaymentHistoryItemResponse, Guid>>> GetHistoryAsync(
        PaymentHistoryFilterRequest request,
        CancellationToken cancellationToken = default);

    Task<AppResponse<string>> RegisterMpesaC2BUrlsAsync(
        CancellationToken cancellationToken = default);

    Task<AppResponse<string>> SimulateMpesaC2BAsync(
        SimulateMpesaC2BRequest request,
        CancellationToken cancellationToken = default);
}
