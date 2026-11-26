using MediatR;
using LE.Application.Contracts.Interfaces.Common;
using LE.Application.Utilities;
using LE.SharedKernel.Dtos.Common;
namespace LE.Application.Features.Shared.OrgSettings.SaveCatalogSetting;
public sealed record SaveCatalogOrgSettingCommand(string Key, string? Value, string? Revision, bool Reset, string ActorId) : IRequest<AppResponse<bool>>, ICacheInvalidatorRequest
{
    public IReadOnlyList<string> GroupVersionKeysToInvalidate => [CacheKeys.GroupVersion("tenant-settings")];
}
