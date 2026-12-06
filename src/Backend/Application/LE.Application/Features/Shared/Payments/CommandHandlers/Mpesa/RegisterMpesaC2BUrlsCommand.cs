using LE.Application.Contracts.Interfaces.Common;
using LE.SharedKernel.Dtos.Common;
using MediatR;

namespace LE.Application.Features.Shared.Payments.CommandHandlers.Mpesa;

public sealed record RegisterMpesaC2BUrlsCommand() : IRequest<AppResponse<string>>, INoCacheInvalidation;
