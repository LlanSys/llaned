using MediatR;
using LE.Application.Features.ControlPlane.Staff.Commands;
using LE.SharedKernel.Dtos.Common;
using LE.SharedKernel.Features.ControlPlane.Staff;

namespace LE.Application.Features.ControlPlane.Staff.Handlers;

internal sealed class InvitePlatformStaffCommandHandler(IPlatformStaffService service) : IRequestHandler<InvitePlatformStaffCommand, AppResponse<bool>>
{
    public Task<AppResponse<bool>> Handle(InvitePlatformStaffCommand request, CancellationToken cancellationToken)
    {
        return service.InviteAsync(request.UserId, request.Request, cancellationToken);
    }
}
