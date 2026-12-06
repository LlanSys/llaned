using LE.Application.Contracts.Interfaces.Common;
using LE.SharedKernel.Dtos.Common;
using MediatR;

namespace LE.Application.Features.IAM.Users.Commands;

public sealed record InviteAdminUserCommand(string UserId, bool PlatformStaffWorkflow = false) : IRequest<AppResponse<bool>>, INoCacheInvalidation;
