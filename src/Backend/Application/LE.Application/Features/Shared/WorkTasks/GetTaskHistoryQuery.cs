using LE.Application.Contracts.Interfaces.Common;
using MediatR;
using LE.SharedKernel.Dtos.Common;
using LE.SharedKernel.Features.Shared.Dashboard;

namespace LE.Application.Features.Shared.WorkTasks;

public sealed record GetTaskHistoryQuery(DashboardTaskKey Task) : IRequest<AppResponse<IReadOnlyList<DashboardTaskHistoryResponse>>>, IUncachedQuery
{
    string IUncachedQuery.CacheBypassReason => "Task history is an audit trail and must be complete.";
}
