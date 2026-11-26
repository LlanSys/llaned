using LE.Application.Contracts.Interfaces.Common;
using MediatR;
using LE.SharedKernel.Dtos.Common;
using LE.SharedKernel.Features.Shared.Dashboard;

namespace LE.Application.Features.Shared.WorkTasks;

public sealed record GetTaskAssigneesQuery(DashboardTaskKey Task, string? Search) : IRequest<AppResponse<IReadOnlyList<DashboardTaskAssigneeResponse>>>, ICachableRequest
{
    public bool BypassCache => true;
    public string CacheGroup => "work-tasks";
    public string Discriminator => "live-actor";
    public string? CacheUserId => null;
    public bool IsVersioned => false;
}
