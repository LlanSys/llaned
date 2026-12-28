using LE.Application.Contracts.Interfaces.Common;
using LE.SharedKernel.Dtos.Common;
using LE.SharedKernel.Features.ControlPlane.Billing.Dtos;
using MediatR;

namespace LE.Application.Features.ControlPlane.Billing.Commands;

/// <summary>Issues an approved invoice and returns its number.</summary>
public sealed record IssueInvoiceCommand(Guid InvoiceId, IssueInvoiceRequest Request) : IRequest<AppResponse<string>>, INoCacheInvalidation;
