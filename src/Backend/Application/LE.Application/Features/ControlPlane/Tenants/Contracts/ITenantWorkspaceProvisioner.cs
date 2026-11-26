using LE.SharedKernel.Dtos.Common;
using LE.SharedKernel.Features.ControlPlane.Tenants.Dtos;
namespace LE.Application.Features.ControlPlane.Tenants.Contracts;
public interface ITenantWorkspaceProvisioner
{
    Task<AppResponse<WorkspaceSetupResponse>> InitializeAsync(Guid tenantId, InitializeWorkspaceRequest? administrator, string actorId, CancellationToken cancellationToken);
    Task<AppResponse<WorkspaceSetupResponse>> GetStatusAsync(Guid tenantId, CancellationToken cancellationToken);
}
