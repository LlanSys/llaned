namespace LE.SharedKernel.Features.ControlPlane.Support;

public sealed record SupportAuditPageResponse(IReadOnlyList<SupportAuditResponse> Items, int TotalRecords, int Page, int PageSize);
