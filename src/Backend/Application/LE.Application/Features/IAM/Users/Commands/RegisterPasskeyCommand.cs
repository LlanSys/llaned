using System.Text.Json;
using LE.SharedKernel.Dtos.Common;
using MediatR;

namespace LE.Application.Features.IAM.Users.Commands;

public record RegisterPasskeyCommand(JsonElement AttestationResponse) : IRequest<AppResponse<bool>>;
