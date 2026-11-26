using LE.Application.Contracts.Interfaces.Common;
using LE.Application.Features.IAM.Permissions.Mappings;
using LE.Application.Utilities;
using LE.Domain.Features.IAM.Contracts;
using LE.Domain.Features.IAM.Permissions.Entities;
using LE.SharedKernel.Dtos.Common;
using LE.SharedKernel.Features.IAM.Permissions.Dtos;
using MediatR;
using Microsoft.Extensions.Logging;

namespace LE.Application.Features.IAM.Permissions.Commands;


public sealed record UpdatePermissionCommand(Guid Id, UpdatePermissionRequest Request, string UserId)
    : IRequest<AppResponse<PermissionResponse>>, ICacheInvalidatorRequest
{
    public IReadOnlyList<string> DirectInvalidationKeys => [CacheKeys.Entity("permissions", Id.ToString())];

    public IReadOnlyList<string> GroupVersionKeysToInvalidate => [CacheKeys.GroupVersion("permissions")];
}
