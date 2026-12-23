namespace LE.SharedKernel.Features.Shared.OrgSettings.Dtos;

public sealed record OrgSettingChangePageResponse(IReadOnlyList<OrgSettingChangeResponse> Items, int TotalRecords, int Page, int PageSize);
