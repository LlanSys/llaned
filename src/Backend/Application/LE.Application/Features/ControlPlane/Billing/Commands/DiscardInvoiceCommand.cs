using LE.Application.Contracts.Interfaces.Common;
using LE.SharedKernel.Dtos.Common;
using LE.SharedKernel.Features.ControlPlane.Billing.Dtos;
using MediatR;

namespace LE.Application.Features.ControlPlane.Billing.Commands;

/// <summary>Drops an invoice that has no number yet and opens its period again.</summary>
public sealed record DiscardInvoiceCommand(Guid InvoiceId, BillingReasonRequest Request) : IRequest<AppResponse<bool>>, INoCacheInvalidation;
