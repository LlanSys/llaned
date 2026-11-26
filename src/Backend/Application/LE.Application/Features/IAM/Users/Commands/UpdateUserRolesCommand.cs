using LE.Application.Contracts.Interfaces.Common;
using LE.Application.Utilities;
using LE.SharedKernel.Dtos.Common;
using LE.SharedKernel.Features.IAM.Users.Dtos;
using MediatR;

namespace LE.Application.Features.IAM.Users.Commands;

public sealed record UpdateUserRolesCommand(string UserId, UpdateUserRolesRequest Request, string UpdatedBy)
    : IRequest<AppResponse<UserRolesResponse>>, ICacheInvalidatorRequest
{
    public IReadOnlyList<string> DirectInvalidationKeys => [CacheKeys.Entity("user-roles", UserId)];
    public IReadOnlyList<string> GroupVersionKeysToInvalidate => [CacheKeys.GroupVersion("iam-admin")];
}
