using LE.Application.Contracts.Interfaces.Common;
using LE.SharedKernel.Dtos.Common;
using MediatR;
using System.Text.Json;

namespace LE.Application.Features.Shared.Payments.CommandHandlers.Mpesa;

public sealed record ProcessMpesaStkCallbackCommand(JsonElement Payload) : IRequest<AppResponse<string>>, INoCacheInvalidation;
