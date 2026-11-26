using MediatR;
using LE.Application.Features.ControlPlane.Staff.Commands;
using LE.SharedKernel.Dtos.Common;
using LE.SharedKernel.Features.ControlPlane.Staff;

namespace LE.Application.Features.ControlPlane.Staff.Handlers;

internal sealed class UpdatePlatformStaffCommandHandler(IPlatformStaffService service) : IRequestHandler<UpdatePlatformStaffCommand, AppResponse<PlatformStaffResponse>>
{
    public Task<AppResponse<PlatformStaffResponse>> Handle(
        UpdatePlatformStaffCommand request,
        CancellationToken cancellationToken
    )
    {
        return service.UpdateAsync(request.UserId, request.Request, cancellationToken);
    }
}
