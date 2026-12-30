using LE.Application.Contracts.Interfaces.Common;
using LE.SharedKernel.Dtos.Common;
using MediatR;

namespace LE.Application.Features.ControlPlane.Billing.Commands;

/// <summary>Calculates a draft again with the rates, tax codes and usage recorded by now.</summary>
public sealed record RecalculateInvoiceCommand(Guid InvoiceId) : IRequest<AppResponse<bool>>, INoCacheInvalidation;
