using LE.Application.Contracts.Interfaces.Common;
using LE.SharedKernel.Dtos.Common;
using LE.SharedKernel.Features.ControlPlane.Billing.Dtos;
using MediatR;

namespace LE.Application.Features.ControlPlane.Billing.Commands;

/// <summary>Calculates an ended period now and saves the result as a draft.</summary>
public sealed record CreateInvoiceCommand(Guid PeriodId, BillingReasonRequest Request) : IRequest<AppResponse<Guid>>, INoCacheInvalidation;
