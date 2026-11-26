using MediatR;
using LE.Application.Contracts.Interfaces.Common;
using LE.SharedKernel.Dtos.Common;
using LE.SharedKernel.Features.Shared.OrgSettings.Dtos;
namespace LE.Application.Features.Shared.OrgSettings.QueryHandlers;
public sealed record GetCatalogOrgSettingsQuery : IRequest<AppResponse<IReadOnlyList<CatalogOrgSettingResponse>>>, ICachableRequest
{
    public string CacheGroup => "tenant-settings";
    public string Discriminator => "catalogue-v1";
    public string? CacheUserId => null;
    public bool IsVersioned => true;
}
