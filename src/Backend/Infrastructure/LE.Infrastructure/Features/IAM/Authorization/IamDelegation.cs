using System.Security.Claims;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using LE.Application.Features.ControlPlane.Modules;
using LE.Application.Features.IAM.Users;
using LE.Domain.Features.IAM.Users.Entities;
using LE.Persistence.Features.IAM.DataContext;

namespace LE.Infrastructure.Features.IAM.Authorization;

internal sealed class IamDelegation(
    IamDBContext iam,
    IHttpContextAccessor http,
    IEffectiveModulePolicy modules,
    RoleManager<AppRole> roleManager)
{
    public bool CanDelegate(IEnumerable<string> permissions)
    {
        var actor = http.HttpContext?.User;
        return actor?.Identity?.IsAuthenticated == true
            && !actor.HasClaim(claim => claim.Type == "support_grant_id")
            && permissions.All(key => !key.StartsWith("control_plane.", StringComparison.OrdinalIgnoreCase)
                && HasPermission(actor, key));
    }

    public async Task<bool> CanChangeRolesAsync(
        IEnumerable<string> previous,
        IEnumerable<string> requested,
        CancellationToken cancellationToken)
    {
        var oldRoles = previous.ToHashSet(StringComparer.OrdinalIgnoreCase);
        var newRoles = requested.ToHashSet(StringComparer.OrdinalIgnoreCase);
        var changed = oldRoles.Except(newRoles, StringComparer.OrdinalIgnoreCase)
            .Concat(newRoles.Except(oldRoles, StringComparer.OrdinalIgnoreCase)).ToArray();

        if (changed.Length == 0)
        {
            return true;
        }

        if (!CanDelegate(["users.manage_roles"]) || changed.Any(name =>
            string.Equals(name.Trim(), RoleAccessRules.BootstrapRole, StringComparison.OrdinalIgnoreCase)))
        {
            return false;
        }

        var names = changed.Select(roleManager.NormalizeKey).ToArray();
        var roles = await iam.Roles.AsNoTracking().Where(role => names.Contains(role.NormalizedName))
            .Select(role => new { role.Id, role.ModuleKey }).ToListAsync(cancellationToken).ConfigureAwait(false);

        if (roles.Count != changed.Length)
        {
            return false;
        }

        var access = await modules.GetAsync(cancellationToken).ConfigureAwait(false);

        if (roles.Any(role => role.ModuleKey is not null && !access.Modules.Contains(role.ModuleKey)))
        {
            return false;
        }

        var ids = roles.Select(role => role.Id).ToArray();
        var keys = await iam.RoleClaims.AsNoTracking()
            .Where(claim => ids.Contains(claim.RoleId) && claim.ClaimType == "permission")
            .Select(claim => claim.ClaimValue!).Distinct().ToArrayAsync(cancellationToken).ConfigureAwait(false);

        // Permissions of a module switched off for the whole deployment stay on roles but give nothing. They must not
        // block the role, yet they return with the module, so the actor's own roles or grants must also hold them.
        var switchedOff = keys.Where(access.PermissionSwitchedOff).ToArray();
        var usable = keys.Except(switchedOff, StringComparer.OrdinalIgnoreCase).ToArray();
        return usable.All(key => access.PermissionRegistered(key) && access.PermissionAvailable(key))
            && CanDelegate(usable)
            && await HoldsStoredAsync(switchedOff, cancellationToken).ConfigureAwait(false);
    }

    private async Task<bool> HoldsStoredAsync(string[] permissions, CancellationToken cancellationToken)
    {
        if (permissions.Length == 0)
        {
            return true;
        }

        var actorId = http.HttpContext?.User.FindFirstValue(ClaimTypes.NameIdentifier);

        if (string.IsNullOrEmpty(actorId))
        {
            return false;
        }

        var fromRoles = from membership in iam.UserRoles.AsNoTracking()
                        join role in iam.Roles.AsNoTracking() on membership.RoleId equals role.Id
                        join claim in iam.RoleClaims.AsNoTracking() on role.Id equals claim.RoleId
                        where membership.UserId == actorId && claim.ClaimType == "permission" && claim.ClaimValue != null
                        select claim.ClaimValue!;

        var direct = iam.UserClaims.AsNoTracking()
            .Where(claim => claim.UserId == actorId && claim.ClaimType == "permission" && claim.ClaimValue != null)
            .Select(claim => claim.ClaimValue!);

        var held = (await fromRoles.ToListAsync(cancellationToken).ConfigureAwait(false))
            .Concat(await direct.ToListAsync(cancellationToken).ConfigureAwait(false))
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        return permissions.All(held.Contains);
    }

    private static bool HasPermission(ClaimsPrincipal actor, string permission)
    {
        return actor.HasClaim(claim => string.Equals(claim.Type, "permission", StringComparison.OrdinalIgnoreCase)
            && string.Equals(claim.Value, permission, StringComparison.OrdinalIgnoreCase));
    }
}
