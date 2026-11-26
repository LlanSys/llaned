using LE.Domain.Features.IAM.Permissions.Entities;
using LE.SharedKernel.Features.IAM.Permissions.Dtos;

namespace LE.Application.Features.IAM.Permissions.Mappings;

public static class PermissionMapping
{
    public static PermissionResponse ToPermissionResponse(this Permission permission)
    {
        ArgumentNullException.ThrowIfNull(permission);

        return new PermissionResponse(
            permission.Id,

            permission.Key,
            permission.Context,
            permission.Resource,
            permission.Action,
            permission.Description,
            permission.IsActive) { ModuleKey = permission.ModuleKey };
    }
}
