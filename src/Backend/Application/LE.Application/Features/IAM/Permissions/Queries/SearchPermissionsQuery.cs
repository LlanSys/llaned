using System.Collections.ObjectModel;
using LE.Application.Contracts.Interfaces.Common;
using LE.Application.Features.IAM.Permissions.Mappings;
using LE.Application.Utilities;
using LE.Domain.Features.IAM.Contracts;
using LE.Domain.Features.IAM.Permissions.Entities;
using LE.SharedKernel.Dtos.Common;
using LE.SharedKernel.Features.IAM.Permissions.Dtos;
using MediatR;
using Microsoft.Extensions.Logging;

namespace LE.Application.Features.IAM.Permissions.Queries;


public sealed record SearchPermissionsQuery(PermissionSearchRequest SearchRequest, string UserId)
    : IRequest<AppResponse<PagedResponse<PermissionResponse, Guid>>>, ICachableRequest
{
    public bool BypassCache => true;
    public string CacheGroup => "permissions";

    public string Discriminator => CacheKeys.Discriminator(SearchRequest);

    public string? CacheUserId => null;

    public bool IsVersioned => true;
}
