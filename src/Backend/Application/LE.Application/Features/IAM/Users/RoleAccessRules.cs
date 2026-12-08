using LE.SharedKernel.Features.IAM.Users.Authorization;

namespace LE.Application.Features.IAM.Users;

public static class RoleAccessRules
{
    public const string BootstrapRole = "System Administrator";
    public const string TenantAdministratorRole = "Tenant Administrator";

    /// <summary>With the role name, identifies the role workspace setup owns. Copies of the template share only this key.</summary>
    public const string TenantAdministratorTemplateKey = "iam-administrator";

    /// <summary>Assigned automatically to student accounts at sign-in; administrators never assign or edit it.</summary>
    public const string StudentRole = StudentAccountAccess.RoleName;

    public static bool IsProtectedRole(string? name)
    {
        return string.Equals(name?.Trim(), BootstrapRole, StringComparison.OrdinalIgnoreCase)
            || string.Equals(name?.Trim(), TenantAdministratorRole, StringComparison.OrdinalIgnoreCase)
            || IsStudentRole(name);
    }

    public static bool IsStudentRole(string? name)
    {
        return string.Equals(name?.Trim(), StudentRole, StringComparison.OrdinalIgnoreCase);
    }
}
