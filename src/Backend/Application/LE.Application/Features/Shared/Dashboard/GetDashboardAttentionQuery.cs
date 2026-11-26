using MediatR;
using LE.Application.Contracts.Interfaces.Common;
using LE.SharedKernel.Dtos.Common;
using LE.SharedKernel.Features.Shared.Dashboard;

namespace LE.Application.Features.Shared.Dashboard;

public sealed record GetDashboardAttentionQuery(DashboardAttentionAccess Access)
    : IRequest<AppResponse<IReadOnlyList<DashboardAttentionItemResponse>>>, ICachableRequest
{
    public bool BypassCache => true;
    public string CacheGroup => "dashboard-attention";
    public string Discriminator => "current-actor";
    public string? CacheUserId => null;
    public bool IsVersioned => false;
}
