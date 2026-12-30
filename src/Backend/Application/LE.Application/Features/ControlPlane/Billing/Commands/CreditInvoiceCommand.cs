using LE.Application.Contracts.Interfaces.Common;
using LE.SharedKernel.Dtos.Common;
using LE.SharedKernel.Features.ControlPlane.Billing.Dtos;
using MediatR;

namespace LE.Application.Features.ControlPlane.Billing.Commands;

/// <summary>Takes an issued invoice back in full and returns the credit note's number.</summary>
public sealed record CreditInvoiceCommand(Guid InvoiceId, CreditInvoiceRequest Request) : IRequest<AppResponse<string>>, INoCacheInvalidation;
