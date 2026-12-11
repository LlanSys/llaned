using LE.SharedKernel.Features.IAM.Users;
using LE.SharedKernel.Features.IAM.Users.Authorization;

namespace LE.Application.Features.IAM.Users;

/// <summary>
/// Which roles may go to lecturers a registrar invites. A registrar can't assign roles, so an administrator approves
/// them in advance; the approval counts only while the role stays free of administrator permissions.
/// </summary>
public static class LecturerInvitationRules
{
    /// <summary>Roles created from these templates start out approved for invited lecturers.</summary>
    public static IReadOnlyList<string> DefaultTemplateKeys
    {
        get;
    } =
        ["assessment-lecturer", "intake-lecturer", "grading-lecturer", "review-lecturer", "reporting-lecturer"];

    public static bool IsEligibleRole(string? roleName, string? templateKey)
    {
        return !string.IsNullOrWhiteSpace(roleName)
            && !RoleAccessRules.IsProtectedRole(roleName)
            && !string.Equals(templateKey, RoleAccessRules.TenantAdministratorTemplateKey, StringComparison.OrdinalIgnoreCase)
            && !string.Equals(templateKey, StudentAccountAccess.TemplateKey, StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>
    /// Administrator permissions belong to the IAM module (people, roles, sign-in, settings) or the Control Panel. Looking
    /// up colleagues in the staff directory is the one IAM permission lecturers need. An unknown module counts as
    /// administrative.
    /// </summary>
    public static bool IsAdministrativePermission(string permission, string? moduleKey)
    {
        ArgumentNullException.ThrowIfNull(permission);
        var key = permission.Trim();

        if (key.StartsWith("control_plane.", StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }

        return moduleKey is null
            || (string.Equals(moduleKey, "iam", StringComparison.OrdinalIgnoreCase)
                && !string.Equals(key, StaffDirectory.SearchPermission, StringComparison.OrdinalIgnoreCase));
    }
}
