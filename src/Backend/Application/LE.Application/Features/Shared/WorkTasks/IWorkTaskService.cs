using LE.SharedKernel.Dtos.Common;
using LE.SharedKernel.Features.Shared.Dashboard;

namespace LE.Application.Features.Shared.WorkTasks;

public interface IWorkTaskService
{
    Task<DashboardTaskCounts> CountsAsync(string kind, CancellationToken cancellationToken);
    Task<AppResponse<DashboardTaskPageResponse>> ListAsync(string kind, string queue, int page, int pageSize, bool canAssignOthers, CancellationToken cancellationToken);
    Task<AppResponse<bool>> AssignAsync(AssignDashboardTaskRequest request, bool canAssignOthers, CancellationToken cancellationToken);
    Task<AppResponse<IReadOnlyList<DashboardTaskAssigneeResponse>>> AssigneesAsync(DashboardTaskKey key, string? search, CancellationToken cancellationToken);
    Task<AppResponse<DashboardTaskHistoryPageResponse>> HistoryAsync(DashboardTaskKey key, int page, int pageSize, CancellationToken cancellationToken);
    Task<Guid?> ReconcileAsync(string kind, Guid? after, CancellationToken cancellationToken);
}
