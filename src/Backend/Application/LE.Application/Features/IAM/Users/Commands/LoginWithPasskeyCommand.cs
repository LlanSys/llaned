using LE.Application.Contracts.Interfaces.Common;
using System.Text.Json;
using LE.SharedKernel.Features.IAM.Users.Dtos;
using LE.SharedKernel.Dtos.Common;
using MediatR;

namespace LE.Application.Features.IAM.Users.Commands;

public sealed record LoginWithPasskeyCommand(string? Username, Guid CorrelationId, JsonElement AssertionResponse) : IRequest<AppResponse<LoginResponse>>, INoCacheInvalidation;
