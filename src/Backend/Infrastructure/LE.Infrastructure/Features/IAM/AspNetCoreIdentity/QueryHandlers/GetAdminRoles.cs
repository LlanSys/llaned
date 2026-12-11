using LE.Application.Features.IAM.Users.Queries;
using LE.Domain.Features.IAM.Users.Entities;
using LE.Persistence.Features.IAM.DataContext;
using LE.SharedKernel.Dtos.Common;
using LE.SharedKernel.Features.IAM.Users.Dtos;
using MediatR;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using LE.Application.Features.IAM.Users.Contracts.Interfaces;

namespace LE.Infrastructure.Features.IAM.AspNetCoreIdentity.QueryHandlers;

internal sealed class GetAdminRoles(RoleManager<AppRole> roleManager, IamDBContext context, IRoleAvailability availability)
    : IRequestHandler<GetAdminRolesQuery, AppResponse<IReadOnlyList<AdminRoleListResponse>>>
{
    public async Task<AppResponse<IReadOnlyList<AdminRoleListResponse>>> Handle(GetAdminRolesQuery request, CancellationToken cancellationToken)
    {
        var available = await availability.AvailableIdsAsync(cancellationToken).ConfigureAwait(false);
        var roles = await roleManager.Roles
            .AsNoTracking()
            .OrderBy(static role => role.Name)
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);

        roles = roles.Where(role => available.Contains(role.Id)).ToList();
        var roleIds = roles.Select(role => role.Id).ToArray();
        var userCounts = await context.UserRoles
            .AsNoTracking()
            .Where(userRole => roleIds.Contains(userRole.RoleId))
            .GroupBy(static userRole => userRole.RoleId)
            .Select(static group => new { RoleId = group.Key, Count = group.Count() })
            .ToDictionaryAsync(static item => item.RoleId, static item => item.Count, cancellationToken)
            .ConfigureAwait(false);

        var result = roles
            .Select(role => new AdminRoleListResponse(
                role.Id,
                role.Name ?? string.Empty,
                role.NormalizedName ?? string.Empty,
                userCounts.GetValueOrDefault(role.Id),
                role.GivenToInvitedLecturers))
            .ToList();

        return AppResponses.Success("Roles loaded.", (IReadOnlyList<AdminRoleListResponse>)result);
    }
}
