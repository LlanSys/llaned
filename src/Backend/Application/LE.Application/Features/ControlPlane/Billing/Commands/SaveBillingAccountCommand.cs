using LE.Application.Contracts.Interfaces.Common;
using LE.SharedKernel.Dtos.Common;
using LE.SharedKernel.Features.ControlPlane.Billing.Dtos;
using MediatR;

namespace LE.Application.Features.ControlPlane.Billing.Commands;

public sealed record SaveBillingAccountCommand(Guid? Id, SaveBillingAccountRequest Request) : IRequest<AppResponse<Guid>>, INoCacheInvalidation;
