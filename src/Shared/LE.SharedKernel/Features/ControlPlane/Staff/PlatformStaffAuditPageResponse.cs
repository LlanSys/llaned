namespace LE.SharedKernel.Features.ControlPlane.Staff;

public sealed record PlatformStaffAuditPageResponse(IReadOnlyList<PlatformStaffAuditResponse> Items, int TotalRecords, int Page, int PageSize);
