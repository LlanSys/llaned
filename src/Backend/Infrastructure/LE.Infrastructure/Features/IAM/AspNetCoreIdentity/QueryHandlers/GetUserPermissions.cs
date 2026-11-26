using LE.Domain.Features.IAM.Users.Enums;
using LE.Application.Features.IAM.Users.Queries;
using LE.Domain.Features.IAM.Users.Entities;
using LE.SharedKernel.Dtos.Common;
using LE.SharedKernel.Features.IAM.Users.Dtos;
using MediatR;
using Microsoft.AspNetCore.Identity;
using LE.Application.Features.ControlPlane.Modules;

namespace LE.Infrastructure.Features.IAM.AspNetCoreIdentity.QueryHandlers;

internal sealed class GetUserPermissions(UserManager<AppUser> userManager, IEffectiveModulePolicy policy)
    : IRequestHandler<GetUserPermissionsQuery, AppResponse<UserPermissionsResponse>>
{
    public async Task<AppResponse<UserPermissionsResponse>> Handle(GetUserPermissionsQuery request, CancellationToken cancellationToken)
    {
        var user = await userManager.FindByIdAsync(request.UserId).ConfigureAwait(false);

        if (user is null || user.Kind != AccountKind.Human)
        {
            return AppResponses.Failure<UserPermissionsResponse>("User not found.");
        }

        var access = await policy.GetAsync(cancellationToken).ConfigureAwait(false);
        var permissions = (await userManager.GetClaimsAsync(user).ConfigureAwait(false))
            .Where(static claim => claim.Type == "permission")
            .Select(static claim => claim.Value)
            .Where(access.PermissionAvailable)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .Order(StringComparer.OrdinalIgnoreCase)
            .ToList();

        return AppResponses.Success("User permissions loaded.", new UserPermissionsResponse(user.Id, user.UserName ?? user.Email ?? user.Id, permissions));
    }
}
