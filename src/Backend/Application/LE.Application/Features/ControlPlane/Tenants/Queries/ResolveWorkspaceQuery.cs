using MediatR;
using LE.SharedKernel.Dtos.Common;
using LE.SharedKernel.Features.ControlPlane.Tenants.Dtos;
using LE.Application.Contracts.Interfaces.Common;
namespace LE.Application.Features.ControlPlane.Tenants.Queries;
public sealed record ResolveWorkspaceQuery(string? Identifier, Guid? TenantId) : IRequest<AppResponse<WorkspaceInfoResponse>>, ICachableRequest
{
    public string CacheGroup => "public-workspace-routing";
    public string Discriminator => Identifier ?? TenantId?.ToString() ?? "default";
    public string? CacheUserId => null;
    public bool IsVersioned => false;
    public bool BypassCache => true;
}
