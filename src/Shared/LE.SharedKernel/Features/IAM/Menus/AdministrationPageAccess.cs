namespace LE.SharedKernel.Features.IAM.Menus;

/// <summary>Operation floors for shipped administration pages, independent of configurable menu visibility.</summary>
public static class AdministrationPageAccess
{
    public static IReadOnlyList<string> PermissionKeys
    {
        get;
    } =
    [
        "menus.view", "tenant-settings.view", "roles.view", "roles.manage_permissions", "users.view", "support.approve", "sign_in.view"
    ];

    public static bool CanOpen(string path, IEnumerable<string> permissions)
    {
        ArgumentNullException.ThrowIfNull(path);
        ArgumentNullException.ThrowIfNull(permissions);
        var keys = permissions.ToHashSet(StringComparer.OrdinalIgnoreCase);
        var route = path.Split('?', '#')[0].TrimEnd('/').ToLowerInvariant();
        return route switch
        {
            "/admin" => PermissionKeys.Any(keys.Contains),
            "/admin/menus" or "/admin/access-catalog" or "/admin/settings" => keys.Contains("menus.view"),
            "/admin/org-settings" => keys.Contains("tenant-settings.view"),
            "/admin/iam" => keys.Contains("roles.view") || keys.Contains("roles.manage_permissions") || keys.Contains("users.view"),
            "/admin/support" => keys.Contains("support.approve"),
            "/admin/sign-in" => keys.Contains("sign_in.view"),
            "/academic/structure" or "/academic/terms" => keys.Contains("academic-structure.view"),
            "/academic/offerings" => keys.Contains("course-offerings.view"),
            "/academic/rosters" => keys.Contains("rosters.view"),
            "/assessment/exams" => keys.Contains("exams.view"),
            "/intake/batches" or "/intake/exceptions" => keys.Contains("intake.view"),
            "/grading/runs" => keys.Contains("grading.view"),
            "/review" => keys.Contains("review.view"),
            "/reporting/marksheets" => keys.Contains("reporting.view"),
            "/reporting/settings" => keys.Contains("reporting.settings"),
            "/student" => keys.Contains("submissions.submit"),
            _ => true
        };
    }
}
