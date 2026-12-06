using MediatR;
using LE.Application.Contracts.Interfaces.Common;
using LE.SharedKernel.Dtos.Common;
using LE.SharedKernel.Features.ControlPlane.Tenants.Dtos;

namespace LE.Application.Features.ControlPlane.Tenants.Queries;

public sealed record GetPlatformDashboardQuery(bool IncludeInvitations)
    : IRequest<AppResponse<PlatformDashboardResponse>>, IUncachedQuery
{
    string IUncachedQuery.CacheBypassReason => "The platform dashboard must reflect approvals and tenant changes immediately.";
}
