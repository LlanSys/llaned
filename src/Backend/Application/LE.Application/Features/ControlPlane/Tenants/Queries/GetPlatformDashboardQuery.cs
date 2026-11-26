using MediatR;
using LE.Application.Contracts.Interfaces.Common;
using LE.SharedKernel.Dtos.Common;
using LE.SharedKernel.Features.ControlPlane.Tenants.Dtos;

namespace LE.Application.Features.ControlPlane.Tenants.Queries;

public sealed record GetPlatformDashboardQuery(bool IncludeInvitations)
    : IRequest<AppResponse<PlatformDashboardResponse>>, ICachableRequest
{
    public bool BypassCache => true;
    public string CacheGroup => "tenants.dashboard";
    public string Discriminator => IncludeInvitations ? "with-invitations" : "tenant-summary";
    public string? CacheUserId => null;
    public bool IsVersioned => true;
}
