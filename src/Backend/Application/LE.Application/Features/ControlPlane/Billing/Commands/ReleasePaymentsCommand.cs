using LE.Application.Contracts.Interfaces.Common;
using LE.SharedKernel.Dtos.Common;
using LE.SharedKernel.Features.ControlPlane.Billing.Dtos;
using MediatR;

namespace LE.Application.Features.ControlPlane.Billing.Commands;

/// <summary>Takes the payments off an invoice and keeps them as the client's credit, so the invoice can be credited.</summary>
public sealed record ReleasePaymentsCommand(Guid InvoiceId, BillingReasonRequest Request) : IRequest<AppResponse<bool>>, INoCacheInvalidation;
