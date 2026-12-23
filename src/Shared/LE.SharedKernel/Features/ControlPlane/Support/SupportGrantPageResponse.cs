namespace LE.SharedKernel.Features.ControlPlane.Support;

public sealed record SupportGrantPageResponse(IReadOnlyList<SupportGrantResponse> Items, int TotalRecords, int Page, int PageSize);
