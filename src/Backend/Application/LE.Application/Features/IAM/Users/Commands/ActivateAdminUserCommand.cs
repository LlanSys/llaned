using LE.Application.Contracts.Interfaces.Common;
using LE.Application.Utilities;
using LE.SharedKernel.Dtos.Common;
using MediatR;

namespace LE.Application.Features.IAM.Users.Commands;

public sealed record ActivateAdminUserCommand(string UserId, string ActivatedBy)
    : IRequest<AppResponse<bool>>, ICacheInvalidatorRequest
{
    public IReadOnlyList<string> DirectInvalidationKeys => [CacheKeys.Entity("iam-admin-users", UserId)];
    public IReadOnlyList<string> GroupVersionKeysToInvalidate => [CacheKeys.GroupVersion("iam-admin")];
}
