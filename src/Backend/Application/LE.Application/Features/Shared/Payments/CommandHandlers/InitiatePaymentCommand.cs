using LE.Application.Contracts.Interfaces.Common;
using LE.SharedKernel.Dtos.Common;
using LE.SharedKernel.Features.Shared.Payments.Dtos;
using MediatR;

namespace LE.Application.Features.Shared.Payments.CommandHandlers;

public sealed record InitiatePaymentCommand(PaymentInitiationRequest Request) : IRequest<AppResponse<PaymentInitiationResponse>>, INoCacheInvalidation;
