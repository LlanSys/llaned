using LE.Application.Contracts.Interfaces.Common;
using LE.SharedKernel.Dtos.Common;
using LE.SharedKernel.Features.ControlPlane.Billing.Dtos;
using MediatR;

namespace LE.Application.Features.ControlPlane.Billing.Commands;

/// <summary>Pays an invoice from the client's credit, oldest payment first.</summary>
public sealed record UseCreditCommand(Guid InvoiceId, BillingReasonRequest Request) : IRequest<AppResponse<bool>>, INoCacheInvalidation;
