using LE.Application.Contracts.Interfaces.Common;
using LE.SharedKernel.Dtos.Common;
using MediatR;
using System.Text.Json;

namespace LE.Application.Features.Shared.Payments.CommandHandlers.Mpesa;

public sealed record ProcessMpesaC2BConfirmationCommand(JsonElement Payload) : IRequest<AppResponse<string>>, INoCacheInvalidation;
