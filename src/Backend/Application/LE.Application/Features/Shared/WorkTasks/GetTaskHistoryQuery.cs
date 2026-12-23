using LE.Application.Contracts.Interfaces.Common;
using MediatR;
using LE.SharedKernel.Dtos.Common;
using LE.SharedKernel.Features.Shared.Dashboard;

namespace LE.Application.Features.Shared.WorkTasks;

public sealed record GetTaskHistoryQuery(DashboardTaskKey Task, int Page = 1, int PageSize = ListPaging.DefaultPageSize)
    : IRequest<AppResponse<DashboardTaskHistoryPageResponse>>, IUncachedQuery
{
    string IUncachedQuery.CacheBypassReason => "Task history is an audit trail and must be complete.";
}
