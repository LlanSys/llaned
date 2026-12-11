using LE.Application.Features.ControlPlane.Modules;
using LE.Application.Features.IAM.Users;
using LE.Domain.Features.ControlPlane.Modules.Entities;
using LE.Persistence.Features.IAM.DataContext;
using Microsoft.EntityFrameworkCore;

namespace LE.Infrastructure.Features.IAM.Authorization;

/// <summary>
/// Reads the roles lecturers invited by a registrar may get. Permissions are read fresh each time, so a role that later
/// gains an administrator permission, or whose module is switched off, stops being given out.
/// </summary>
internal sealed class InvitedLecturerRoles(IamDBContext iam, IEffectiveModulePolicy modules)
{
    /// <summary>Names of the approved roles that are still eligible, in name order.</summary>
    public async Task<IReadOnlyList<string>> GrantableNamesAsync(CancellationToken cancellationToken)
    {
        var roles = await iam.Roles.AsNoTracking()
            .Where(role => role.GivenToInvitedLecturers && !role.IsDeleted)
            .OrderBy(role => role.Name)
            .Select(role => new Candidate(role.Id, role.Name, role.TemplateKey, role.ModuleKey))
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);

        var eligible = await EligibleAsync(roles, cancellationToken).ConfigureAwait(false);
        return eligible.Select(role => role.Name!).ToList();
    }

    /// <summary>Whether a role could be approved for invited lecturers, whatever its current approval.</summary>
    public async Task<bool> IsEligibleAsync(string roleId, CancellationToken cancellationToken)
    {
        var roles = await iam.Roles.AsNoTracking()
            .Where(role => role.Id == roleId && !role.IsDeleted)
            .Select(role => new Candidate(role.Id, role.Name, role.TemplateKey, role.ModuleKey))
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);

        return (await EligibleAsync(roles, cancellationToken).ConfigureAwait(false)).Count == 1;
    }

    private async Task<List<Candidate>> EligibleAsync(List<Candidate> roles, CancellationToken cancellationToken)
    {
        roles = roles.Where(role => LecturerInvitationRules.IsEligibleRole(role.Name, role.TemplateKey)).ToList();

        if (roles.Count == 0)
        {
            return roles;
        }

        var ids = roles.Select(role => role.Id).ToArray();
        var claims = await iam.RoleClaims.AsNoTracking()
            .Where(claim => ids.Contains(claim.RoleId) && claim.ClaimType == "permission")
            .Select(claim => new { claim.RoleId, claim.ClaimValue })
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);

        var permissions = claims.GroupBy(claim => claim.RoleId)
            .ToDictionary(group => group.Key, group => group.Select(claim => claim.ClaimValue ?? string.Empty).ToArray());

        var access = await modules.GetAsync(cancellationToken).ConfigureAwait(false);
        var catalogue = access.Catalogue.Where(entry => entry.Kind == ModuleCatalogueKind.Permission)
            .GroupBy(entry => entry.Key, StringComparer.OrdinalIgnoreCase)
            .ToDictionary(group => group.Key, group => group.First().ModuleKey, StringComparer.OrdinalIgnoreCase);

        string? ModuleOf(string key)
        {
            return catalogue.TryGetValue(key, out var module) ? module : access.PrivatePermissionModules.GetValueOrDefault(key);
        }

        return roles.Where(role => (role.ModuleKey is null || access.Modules.Contains(role.ModuleKey))
            && permissions.TryGetValue(role.Id, out var keys) && keys.Length > 0
            && keys.All(key => access.PermissionRegistered(key) && access.PermissionAvailable(key)
                && !LecturerInvitationRules.IsAdministrativePermission(key, ModuleOf(key))))
            .ToList();
    }

    private sealed record Candidate(string Id, string? Name, string? TemplateKey, string? ModuleKey);
}
