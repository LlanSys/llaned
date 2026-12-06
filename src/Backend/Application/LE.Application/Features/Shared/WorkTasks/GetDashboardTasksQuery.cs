using LE.Application.Contracts.Interfaces.Common;
using MediatR;
using LE.SharedKernel.Dtos.Common;
using LE.SharedKernel.Features.Shared.Dashboard;

namespace LE.Application.Features.Shared.WorkTasks;

public sealed record GetDashboardTasksQuery(string Kind, string Queue, int Page, int PageSize, bool CanAssignOthers) : IRequest<AppResponse<DashboardTaskPageResponse>>, IUncachedQuery
{
    string IUncachedQuery.CacheBypassReason => "Tasks are assigned and completed by other users and background jobs, so reads stay live.";
}
