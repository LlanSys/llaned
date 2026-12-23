namespace LE.SharedKernel.Features.Shared.Dashboard;

public sealed record DashboardTaskHistoryPageResponse(IReadOnlyList<DashboardTaskHistoryResponse> Items, int TotalRecords, int Page, int PageSize);
