using MediatR;
using LE.SharedKernel.Dtos.Common;
using LE.SharedKernel.Features.ControlPlane.Tenants.Dtos;
using LE.Application.Contracts.Interfaces.Common;
namespace LE.Application.Features.ControlPlane.Tenants.Queries;
public sealed record ResolveWorkspaceQuery(string? Identifier, Guid? TenantId) : IRequest<AppResponse<WorkspaceInfoResponse>>, IUncachedQuery
{
    string IUncachedQuery.CacheBypassReason => "Workspace routing is a security boundary and must follow tenant status and host changes immediately.";
}
