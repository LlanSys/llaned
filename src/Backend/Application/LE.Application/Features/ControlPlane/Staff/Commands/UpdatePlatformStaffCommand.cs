using LE.Application.Contracts.Interfaces.Common;
using MediatR;
using LE.SharedKernel.Dtos.Common;
using LE.SharedKernel.Features.ControlPlane.Staff;

namespace LE.Application.Features.ControlPlane.Staff.Commands;

public sealed record UpdatePlatformStaffCommand(string UserId, UpdatePlatformStaffRequest Request) : IRequest<AppResponse<PlatformStaffResponse>>, INoCacheInvalidation;
