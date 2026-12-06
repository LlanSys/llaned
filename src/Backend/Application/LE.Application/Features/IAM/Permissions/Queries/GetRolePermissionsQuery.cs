using LE.Application.Contracts.Interfaces.Common;
using LE.Application.Utilities;
using LE.SharedKernel.Dtos.Common;
using LE.SharedKernel.Features.IAM.Permissions.Dtos;
using MediatR;

namespace LE.Application.Features.IAM.Permissions.Queries;

public sealed record GetRolePermissionsQuery(string RoleId, string UserId)
    : IRequest<AppResponse<RolePermissionsResponse>>, IUncachedQuery
{
    string IUncachedQuery.CacheBypassReason => "Role permissions are security-sensitive; a revoked permission must not appear granted.";
}
