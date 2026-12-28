using LE.Application.Contracts.Interfaces.Common;
using LE.SharedKernel.Dtos.Common;
using LE.SharedKernel.Features.ControlPlane.Billing.Dtos;
using MediatR;

namespace LE.Application.Features.ControlPlane.Billing.Commands;

/// <summary>Approves a draft and, when no tax reference has to be entered, issues it. Returns the number, or an empty text while it waits for the reference.</summary>
public sealed record ApproveInvoiceCommand(Guid InvoiceId, ApproveInvoiceRequest Request) : IRequest<AppResponse<string>>, INoCacheInvalidation;
