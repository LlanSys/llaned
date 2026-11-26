using LE.Application.Contracts.Interfaces.Common;
using LE.Application.Utilities;
using LE.Domain.Features.IAM.Contracts;
using LE.SharedKernel.Dtos.Common;
using MediatR;
using Microsoft.Extensions.Logging;

namespace LE.Application.Features.IAM.Permissions.Commands;


public sealed record DeletePermissionCommand(Guid Id, string UserId)
    : IRequest<AppResponse<bool>>, ICacheInvalidatorRequest
{
    public IReadOnlyList<string> DirectInvalidationKeys => [CacheKeys.Entity("permissions", Id.ToString())];

    public IReadOnlyList<string> GroupVersionKeysToInvalidate => [CacheKeys.GroupVersion("permissions")];
}
