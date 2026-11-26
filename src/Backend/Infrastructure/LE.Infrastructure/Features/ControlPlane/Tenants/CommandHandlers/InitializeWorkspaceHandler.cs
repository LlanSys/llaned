using MediatR;
using LE.Application.Features.ControlPlane.Tenants.Commands;
using LE.Application.Features.ControlPlane.Tenants.Contracts;
using LE.SharedKernel.Dtos.Common;
using LE.SharedKernel.Features.ControlPlane.Tenants.Dtos;
namespace LE.Infrastructure.Features.ControlPlane.Tenants.CommandHandlers;
internal sealed class InitializeWorkspaceHandler(ITenantWorkspaceProvisioner provisioner) : IRequestHandler<InitializeWorkspaceCommand, AppResponse<WorkspaceSetupResponse>>
{
 public Task<AppResponse<WorkspaceSetupResponse>> Handle(InitializeWorkspaceCommand request, CancellationToken ct) => provisioner.InitializeAsync(request.TenantId, request.Request, request.ActorId, ct);
}
