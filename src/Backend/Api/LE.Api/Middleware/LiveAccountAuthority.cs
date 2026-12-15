using LE.Application.Features.ControlPlane.Modules;
using LE.Domain.Shared;
using LE.Persistence.Features.IAM.DataContext;
using LE.SharedKernel.Features.ControlPlane;
using Microsoft.EntityFrameworkCore;

namespace LE.Api.Middleware;

/// <summary>
/// Reads an account's live authority: the active account, its role memberships and direct grants, filtered by active
/// permission definitions and the workspace's module entitlements. Display role names never grant permissions. Used for
/// bearer sessions (<see cref="LiveAuthorityMiddleware"/>) and offline device tokens alike.
/// </summary>
internal static class LiveAccountAuthority
{
    /// <summary>The account's live authority, or null when it is missing, inactive or deleted.</summary>
    public static async Task<LiveAccount?> LoadAsync(
        IamDBContext iam,
        IEffectiveModulePolicy modules,
        string? userId,
        Guid tenantId,
        bool proxy,
        CancellationToken cancellationToken)
    {
        var account = await iam.Users.AsNoTracking()
            .Where(user => user.Id == userId && user.TenantId == tenantId && user.IsActive && !user.IsDeleted)
            .Select(user => new { user.RequiresAdministratorSetup, user.TwoFactorEnabled, user.EmailConfirmed, user.Kind, user.StudentId })
            .SingleOrDefaultAsync(cancellationToken).ConfigureAwait(false);

        if (account is null)
        {
            return null;
        }

        if (account.RequiresAdministratorSetup)
        {
            return new LiveAccount(account.EmailConfirmed, account.TwoFactorEnabled, account.Kind, account.StudentId, [], [], false);
        }

        var roles = from membership in iam.UserRoles.AsNoTracking()
                    join role in iam.Roles.AsNoTracking() on membership.RoleId equals role.Id
                    where membership.UserId == userId && role.TenantId == tenantId && !role.IsDeleted && role.Name != null
                    select role;

        var access = await modules.GetAsync(cancellationToken).ConfigureAwait(false);
        // Role module keys are stored normalized; compare against normalized keys so the SQL IN list matches on every provider.
        var enabledModules = access.Modules.Select(ModuleKeys.Normalize).ToArray();
        var availableRoles = roles.Where(role => role.ModuleKey == null || enabledModules.Contains(role.ModuleKey));
        var roleNames = await availableRoles.Select(role => role.Name!)
            .ToArrayAsync(cancellationToken).ConfigureAwait(false);

        var rolePermissions = from role in availableRoles
                              join claim in iam.RoleClaims.AsNoTracking() on role.Id equals claim.RoleId
                              where claim.ClaimType == "permission" && claim.ClaimValue != null
                              select claim.ClaimValue!;

        var directClaims = await iam.UserClaims.AsNoTracking()
            .Where(claim => claim.UserId == userId && claim.ClaimValue != null
                && (claim.ClaimType == "permission" || claim.ClaimType == PlatformAccess.StaffClaim))
            .Select(claim => new { claim.ClaimType, claim.ClaimValue })
            .ToArrayAsync(cancellationToken).ConfigureAwait(false);

        var grantedByRole = await rolePermissions.Distinct().ToArrayAsync(cancellationToken).ConfigureAwait(false);
        var permissions = directClaims.Where(claim => claim.ClaimType == "permission").Select(claim => claim.ClaimValue!)
            .Concat(grantedByRole.Where(key => !key.StartsWith("control_plane.", StringComparison.OrdinalIgnoreCase)))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .Where(key => !string.IsNullOrWhiteSpace(key))
            .Where(key => key.StartsWith("control_plane.", StringComparison.OrdinalIgnoreCase)
                ? !proxy && PlatformPermissions.IsDefined(key) : access.PermissionRegistered(key) && access.PermissionAvailable(key))
            .ToArray();

        var isStaff = !proxy && directClaims.Any(claim => claim.ClaimType == PlatformAccess.StaffClaim && claim.ClaimValue == "true");
        return new LiveAccount(account.EmailConfirmed, account.TwoFactorEnabled, account.Kind, account.StudentId, roleNames, permissions, isStaff);
    }
}
