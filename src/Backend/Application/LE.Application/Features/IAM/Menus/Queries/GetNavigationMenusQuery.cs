using LE.Application.Contracts.Interfaces.Common;
using LE.Application.Features.IAM.Menus.Mappings;
using LE.Application.Utilities;
using LE.Domain.Features.IAM.Contracts;
using LE.SharedKernel.Dtos.Common;
using LE.SharedKernel.Features.IAM.Menus.Dtos;
using MediatR;
using Microsoft.Extensions.Logging;

namespace LE.Application.Features.IAM.Menus.Queries;


public sealed record GetNavigationMenusQuery(string Placement, IReadOnlyList<string> PermissionKeys, string UserId, IReadOnlyList<string>? RoleNames = null)
    : IRequest<AppResponse<IReadOnlyList<MenuResponse>>>, IUncachedQuery
{
    string IUncachedQuery.CacheBypassReason => "Navigation is filtered by the caller's current roles and permissions, which are security-sensitive.";
}
