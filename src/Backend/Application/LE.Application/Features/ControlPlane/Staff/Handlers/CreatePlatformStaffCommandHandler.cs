using MediatR;
using LE.Application.Features.ControlPlane.Staff.Commands;
using LE.SharedKernel.Dtos.Common;
using LE.SharedKernel.Features.ControlPlane.Staff;

namespace LE.Application.Features.ControlPlane.Staff.Handlers;

internal sealed class CreatePlatformStaffCommandHandler(IPlatformStaffService service) : IRequestHandler<CreatePlatformStaffCommand, AppResponse<PlatformStaffResponse>>
{
    public Task<AppResponse<PlatformStaffResponse>> Handle(
        CreatePlatformStaffCommand request,
        CancellationToken cancellationToken
    )
    {
        return service.CreateAsync(request.Request, cancellationToken);
    }
}
