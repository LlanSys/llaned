using LE.Application.Contracts.Interfaces.Common;
using LE.Application.Utilities;
using LE.SharedKernel.Dtos.Common;
using LE.SharedKernel.Features.Shared.OrgSettings.Dtos;
using MediatR;

namespace LE.Application.Features.Shared.OrgSettings.QueryHandlers;

public record GetOrgSettingByKeyQuery(string Key)
    : IRequest<AppResponse<OrgSettingResponse>>, ICachableRequest
{
    public string CacheGroup => "tenant-settings";
    public string Discriminator => Key;
    public string? CacheUserId => null;
    public bool IsVersioned => true;
}
