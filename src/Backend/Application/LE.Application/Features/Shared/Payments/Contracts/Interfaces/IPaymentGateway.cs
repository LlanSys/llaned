using LE.Domain.Features.Shared.Payments.Entities;
using LE.SharedKernel.Dtos.Common;
using LE.SharedKernel.Features.Shared.Payments.Dtos;

namespace LE.Application.Features.Shared.Payments.Contracts.Interfaces;

public interface IPaymentGateway
{
    Task<AppResponse<PaymentInitiationResponse>> InitiateAsync(
        PaymentRecord record,
        PaymentInitiationRequest request,
        CancellationToken cancellationToken = default);

    Task<AppResponse<PaymentStatusResponse>> GetStatusAsync(
        string paymentReference,
        string? provider = null,
        CancellationToken cancellationToken = default);
}
