using LE.Application.Contracts.Interfaces.Common;
using LE.SharedKernel.Dtos.Common;
using LE.SharedKernel.Features.ControlPlane.Billing.Dtos;
using MediatR;

namespace LE.Application.Features.ControlPlane.Billing.Commands;

/// <summary>Takes a wrong entry back with a second one. The invoices it covered are owed again.</summary>
public sealed record ReversePaymentCommand(Guid PaymentId, BillingReasonRequest Request) : IRequest<AppResponse<bool>>, INoCacheInvalidation;
