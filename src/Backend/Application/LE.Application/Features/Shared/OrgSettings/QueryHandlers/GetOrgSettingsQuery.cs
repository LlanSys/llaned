using LE.Application.Contracts.Interfaces.Common;
using LE.SharedKernel.Dtos.Common;
using LE.SharedKernel.Features.Shared.OrgSettings.Dtos;
using MediatR;
using System.Collections.Generic;

namespace LE.Application.Features.Shared.OrgSettings.QueryHandlers;

public record GetOrgSettingsQuery
    : IRequest<AppResponse<IEnumerable<OrgSettingResponse>>>, ICachableRequest
{
    public string CacheGroup => "tenant-settings";
    public string Discriminator => "all";
    public string? CacheUserId => null;
    public bool IsVersioned => true;
}
