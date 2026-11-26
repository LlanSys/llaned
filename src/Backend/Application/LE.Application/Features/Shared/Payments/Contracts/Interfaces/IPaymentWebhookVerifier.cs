using LE.SharedKernel.Dtos.Common;
using LE.SharedKernel.Features.Shared.Payments.Dtos;

namespace LE.Application.Features.Shared.Payments.Contracts.Interfaces;

public interface IPaymentWebhookVerifier
{
    Task<AppResponse<PaymentWebhookVerificationResponse>> VerifyAsync(
        string provider,
        string payload,
        string signatureHeader,
        CancellationToken cancellationToken = default);
}
