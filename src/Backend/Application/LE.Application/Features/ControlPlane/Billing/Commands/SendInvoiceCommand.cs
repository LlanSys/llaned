using LE.Application.Contracts.Interfaces.Common;
using LE.SharedKernel.Dtos.Common;
using MediatR;

namespace LE.Application.Features.ControlPlane.Billing.Commands;

/// <summary>Emails an issued document again to the account's billing addresses.</summary>
public sealed record SendInvoiceCommand(Guid InvoiceId) : IRequest<AppResponse<bool>>, INoCacheInvalidation;
