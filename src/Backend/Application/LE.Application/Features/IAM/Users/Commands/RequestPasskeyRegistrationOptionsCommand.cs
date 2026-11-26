using System.Text.Json;
using LE.SharedKernel.Dtos.Common;
using MediatR;

namespace LE.Application.Features.IAM.Users.Commands;

public record RequestPasskeyRegistrationOptionsCommand : IRequest<AppResponse<JsonElement>>;
