using LE.Application.Contracts.Interfaces.Common;
using LE.SharedKernel.Dtos.Common;
using MediatR;

namespace LE.Application.Features.IAM.Users.Commands;

public sealed record DisableTotpCommand(string UserId, string DisabledBy)
    : IRequest<AppResponse<bool>>, INoCacheInvalidation;
