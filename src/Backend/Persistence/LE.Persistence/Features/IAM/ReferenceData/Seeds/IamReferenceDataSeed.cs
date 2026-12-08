using LE.Domain.Features.IAM.ReferenceData.Entities;

namespace LE.Persistence.Features.IAM.ReferenceData.Seeds;

internal static class IamReferenceDataSeed
{
    private static readonly DateTimeOffset SeedCreatedAt = new(new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc));
    private static readonly Guid SeedTenantId = new("0194f700-0000-7000-8000-000000000001");

    internal static IReadOnlyList<PermissionContext> PermissionContexts =>
    [


        CreateContext("018fd81d-2c94-7ad0-a4a3-f1edb9d10103", "IAM", "Identity and Access", "Users, roles, permissions, sessions, and devices."),
        CreateContext("018fd81d-2c94-7ad0-a4a3-f1edb9d10104", "Platform", "Platform", "Cross-cutting platform configuration and navigation."),
        CreateContext("018fd81d-2c94-7ad0-a4a3-f1edb9d10106", "ControlPlane", "Control Plane", "Tenant approval and deployment administration."),
        CreateContext("018fd81d-2c94-7ad0-a4a3-f1edb9d10105", "Shared", "Shared", "Cross-cutting platform services and reusable capability showcases."),
        CreateContext("018fd81d-2c94-7ad0-a4a3-f1edb9d10108", "Assessment", "Assessment", "Exams, questions, marking schemes and moderation."),
        CreateContext("018fd81d-2c94-7ad0-a4a3-f1edb9d10109", "Intake", "Intake", "Returned scripts: upload, student matching, answer reading and exceptions."),
        CreateContext("018fd81d-2c94-7ad0-a4a3-f1edb9d10110", "Grading", "Grading", "Script marking against the scheme: deterministic scores, model readings, review flags and audit."),
        CreateContext("018fd81d-2c94-7ad0-a4a3-f1edb9d10112", "Review", "Review", "Lecturer review of suggested marks, moderation and release to students."),
        CreateContext("018fd81d-2c94-7ad0-a4a3-f1edb9d10113", "Reporting", "Reporting", "Course results, marksheets and exports."),
        CreateContext("018fd81d-2c94-7ad0-a4a3-f1edb9d10111", "Submissions", "Student Submissions", "Students uploading their own scripts to submission windows."),
        CreateContext("018fd81d-2c94-7ad0-a4a3-f1edb9d10107", "AcademicRegistry", "Academic Registry", "Teaching structure, terms, course offerings and student rosters.")
    ];

    internal static IReadOnlyList<PermissionResource> PermissionResources =>
    [



        CreateResource("018fd81d-2c94-7ad0-a4a3-f1edb9d10204", "menus", "Menus", "Platform", "Navigation registry and menu visibility."),
        CreateResource("018fd81d-2c94-7ad0-a4a3-f1edb9d10205", "permissions", "Permissions", "IAM", "Permission catalog and assignment surface."),
        CreateResource("018fd81d-2c94-7ad0-a4a3-f1edb9d10206", "roles", "Roles", "IAM", "Role catalog and permission bundles."),
        CreateResource("018fd81d-2c94-7ad0-a4a3-f1edb9d10207", "users", "Users", "IAM", "Application user accounts."),
        CreateResource("018fd81d-2c94-7ad0-a4a3-f1edb9d10209", "control_plane", "Control Plane", "ControlPlane", "Tenant and stamp administration."),
        CreateResource("018fd81d-2c94-7ad0-a4a3-f1edb9d10208", "payments", "Payments", "Shared", "Payment checkout, status, and provider administration." ),
        CreateResource("018fd81d-2c94-7ad0-a4a3-f1edb9d10213", "staff-directory", "Staff Directory", "IAM", "Read-only names and emails of active workspace users."),
        CreateResource("018fd81d-2c94-7ad0-a4a3-f1edb9d10214", "exams", "Exams", "Assessment", "Exams with their questions, marking schemes and moderation."),
        CreateResource("018fd81d-2c94-7ad0-a4a3-f1edb9d10215", "intake", "Script Intake", "Intake", "Script batches, matched students, transcribed answers and exceptions."),
        CreateResource("018fd81d-2c94-7ad0-a4a3-f1edb9d10216", "grading", "Grading", "Grading", "Grading runs, script grades, criterion scores and grading audit."),
        CreateResource("018fd81d-2c94-7ad0-a4a3-f1edb9d10218", "review", "Review", "Review", "Final marks, approvals, moderation samples and release."),
        CreateResource("018fd81d-2c94-7ad0-a4a3-f1edb9d10219", "reporting", "Reporting", "Reporting", "Marksheets, weights and grade scales."),
        CreateResource("018fd81d-2c94-7ad0-a4a3-f1edb9d10217", "submissions", "Student Submissions", "Submissions", "A student's own uploads to open submission windows."),
        CreateResource("018fd81d-2c94-7ad0-a4a3-f1edb9d10210", "academic-structure", "Academic Structure", "AcademicRegistry", "Faculties, departments, programmes, courses and terms."),
        CreateResource("018fd81d-2c94-7ad0-a4a3-f1edb9d10211", "course-offerings", "Course Offerings", "AcademicRegistry", "Courses taught in a term and their lecturers."),
        CreateResource("018fd81d-2c94-7ad0-a4a3-f1edb9d10212", "rosters", "Rosters", "AcademicRegistry", "Students enrolled on course offerings.")
    ];

    internal static IReadOnlyList<PermissionAction> PermissionActions =>
    [
        CreateAction("018fd81d-2c94-7ad0-a4a3-f1edb9d10301", "view", "View", "Read and list records."),
        CreateAction("018fd81d-2c94-7ad0-a4a3-f1edb9d10302", "create", "Create", "Create new records."),
        CreateAction("018fd81d-2c94-7ad0-a4a3-f1edb9d10303", "edit", "Edit", "Update existing records."),
        CreateAction("018fd81d-2c94-7ad0-a4a3-f1edb9d10304", "delete", "Delete", "Soft-delete or remove records."),
        CreateAction("018fd81d-2c94-7ad0-a4a3-f1edb9d10305", "deactivate", "Deactivate", "Disable active records or accounts."),
        CreateAction("018fd81d-2c94-7ad0-a4a3-f1edb9d10306", "manage_permissions", "Manage permissions", "Assign or revoke permissions."),
        CreateAction("018fd81d-2c94-7ad0-a4a3-f1edb9d10307", "manage_roles", "Manage roles", "Assign or revoke roles."),
        CreateAction("018fd81d-2c94-7ad0-a4a3-f1edb9d10309", "manage", "Manage", "Manage a platform capability."),
        CreateAction("018fd81d-2c94-7ad0-a4a3-f1edb9d10308", "admin", "Administer", "Perform restricted provider administration actions."),
        CreateAction("018fd81d-2c94-7ad0-a4a3-f1edb9d10310", "import", "Import", "Import records from a file."),
        CreateAction("018fd81d-2c94-7ad0-a4a3-f1edb9d10311", "search", "Search", "Look up records for selection."),
        CreateAction("018fd81d-2c94-7ad0-a4a3-f1edb9d10312", "author", "Author", "Write and edit content."),
        CreateAction("018fd81d-2c94-7ad0-a4a3-f1edb9d10313", "moderate", "Moderate", "Approve or return work for changes."),
        CreateAction("018fd81d-2c94-7ad0-a4a3-f1edb9d10314", "publish", "Publish", "Release approved work."),
        CreateAction("018fd81d-2c94-7ad0-a4a3-f1edb9d10315", "manage-all", "Manage all", "Act on every record in the workspace regardless of assignment."),
        CreateAction("018fd81d-2c94-7ad0-a4a3-f1edb9d10316", "upload", "Upload", "Upload files for processing."),
        CreateAction("018fd81d-2c94-7ad0-a4a3-f1edb9d10317", "resolve", "Resolve", "Work through exceptions that need a person."),
        CreateAction("018fd81d-2c94-7ad0-a4a3-f1edb9d10318", "run", "Run", "Start, cancel or repeat a processing run."),
        CreateAction("018fd81d-2c94-7ad0-a4a3-f1edb9d10319", "windows", "Windows", "Open, extend and close submission windows."),
        CreateAction("018fd81d-2c94-7ad0-a4a3-f1edb9d10320", "submit", "Submit", "Hand in your own work."),
        CreateAction("018fd81d-2c94-7ad0-a4a3-f1edb9d10321", "mark", "Mark", "Edit, approve and submit marks."),
        CreateAction("018fd81d-2c94-7ad0-a4a3-f1edb9d10322", "release", "Release", "Let students see final marks."),
        CreateAction("018fd81d-2c94-7ad0-a4a3-f1edb9d10323", "issue", "Issue", "Issue numbered official copies."),
        CreateAction("018fd81d-2c94-7ad0-a4a3-f1edb9d10324", "settings", "Settings", "Change how a module works.")
    ];

    internal static IReadOnlyList<MenuPlacement> MenuPlacements =>
    [
        CreatePlacement("018fd81d-2c94-7ad0-a4a3-f1edb9d10401", "Sidebar", "Sidebar", "Main application navigation."),
        CreatePlacement("018fd81d-2c94-7ad0-a4a3-f1edb9d10402", "AdminCenter", "Admin Center", "Administration landing tiles."),
        CreatePlacement("018fd81d-2c94-7ad0-a4a3-f1edb9d10403", "ControlPanel", "Control Panel", "Platform control plane tiles.")
    ];

    internal static IReadOnlyList<MenuIcon> MenuIcons =>
    [
        CreateIcon("018fd81d-2c94-7ad0-a4a3-f1edb9d10501", "AccountTree", "Account tree"),
        CreateIcon("018fd81d-2c94-7ad0-a4a3-f1edb9d10502", "AdminPanelSettings", "Admin panel"),
        CreateIcon("018fd81d-2c94-7ad0-a4a3-f1edb9d10503", "AutoStories", "Story/book"),
        CreateIcon("018fd81d-2c94-7ad0-a4a3-f1edb9d10504", "Badge", "Badge"),
        CreateIcon("018fd81d-2c94-7ad0-a4a3-f1edb9d10505", "Business", "Business"),
        CreateIcon("018fd81d-2c94-7ad0-a4a3-f1edb9d10506", "Dashboard", "Dashboard"),
        CreateIcon("018fd81d-2c94-7ad0-a4a3-f1edb9d10507", "Devices", "Devices"),
        CreateIcon("018fd81d-2c94-7ad0-a4a3-f1edb9d10508", "Group", "Group"),
        CreateIcon("018fd81d-2c94-7ad0-a4a3-f1edb9d10509", "LockPerson", "Security lock"),
        CreateIcon("018fd81d-2c94-7ad0-a4a3-f1edb9d10510", "Menu", "Generic menu"),
        CreateIcon("018fd81d-2c94-7ad0-a4a3-f1edb9d10511", "MenuOpen", "Menu"),
        CreateIcon("018fd81d-2c94-7ad0-a4a3-f1edb9d10512", "Settings", "Settings"),
        CreateIcon("018fd81d-2c94-7ad0-a4a3-f1edb9d10513", "CreditCard", "Credit card"),
        CreateIcon("018fd81d-2c94-7ad0-a4a3-f1edb9d10514", "Dns", "DNS/platform"),
        CreateIcon("018fd81d-2c94-7ad0-a4a3-f1edb9d10515", "School", "School"),
        CreateIcon("018fd81d-2c94-7ad0-a4a3-f1edb9d10516", "CalendarMonth", "Calendar"),
        CreateIcon("018fd81d-2c94-7ad0-a4a3-f1edb9d10517", "Class", "Class"),
        CreateIcon("018fd81d-2c94-7ad0-a4a3-f1edb9d10518", "Quiz", "Quiz"),
        CreateIcon("018fd81d-2c94-7ad0-a4a3-f1edb9d10519", "DocumentScanner", "Document scanner"),
        CreateIcon("018fd81d-2c94-7ad0-a4a3-f1edb9d10520", "ReportProblem", "Report problem"),
        CreateIcon("018fd81d-2c94-7ad0-a4a3-f1edb9d10521", "Grading", "Grading"),
        CreateIcon("018fd81d-2c94-7ad0-a4a3-f1edb9d10522", "RateReview", "Rate review"),
        CreateIcon("018fd81d-2c94-7ad0-a4a3-f1edb9d10523", "Assignment", "Assignment"),
        CreateIcon("018fd81d-2c94-7ad0-a4a3-f1edb9d10524", "Tune", "Tune")
    ];

    internal static IReadOnlyList<MenuRoute> MenuRoutes =>
    [
        CreateRoute("018fd81d-2c94-7ad0-a4a3-f1edb9d10601", "dashboard", "Dashboard", "/dashboard", "Sidebar"),
        CreateRoute("018fd81d-2c94-7ad0-a4a3-f1edb9d10602", "admin-center", "Admin Center", "/admin", "Sidebar"),
        CreateRoute("018fd81d-2c94-7ad0-a4a3-f1edb9d10603", "solution-overview", "Solution Overview", "/overview", "Sidebar"),



        CreateRoute("018fd81d-2c94-7ad0-a4a3-f1edb9d10607", "admin-menus", "Menus", "/admin/menus", "AdminCenter"),
        CreateRoute("018fd81d-2c94-7ad0-a4a3-f1edb9d10608", "admin-permissions", "Permissions", "/admin/permissions", "AdminCenter"),
        CreateRoute("018fd81d-2c94-7ad0-a4a3-f1edb9d10609", "admin-roles", "Roles", "/admin/roles", "AdminCenter"),
        CreateRoute("018fd81d-2c94-7ad0-a4a3-f1edb9d10610", "admin-settings", "Settings", "/admin/settings", "AdminCenter"),
        CreateRoute("018fd81d-2c94-7ad0-a4a3-f1edb9d10611", "admin-user-devices", "User Devices", "/admin/user-devices", "AdminCenter"),
        CreateRoute("018fd81d-2c94-7ad0-a4a3-f1edb9d10612", "admin-users", "Users", "/admin/users", "AdminCenter"),
        CreateRoute("018fd81d-2c94-7ad0-a4a3-f1edb9d10613", "admin-access-catalog", "Access Catalog", "/admin/access-catalog", "AdminCenter"),
        CreateRoute("018fd81d-2c94-7ad0-a4a3-f1edb9d10614", "features", "Features", "/features", "Sidebar"),
        CreateRoute("018fd81d-2c94-7ad0-a4a3-f1edb9d10615", "features-payments", "Payments", "/payments", "Sidebar"),
        CreateRoute("018fd81d-2c94-7ad0-a4a3-f1edb9d10616", "control-panel", "Control Panel", "/control-panel", "Sidebar"),
        CreateRoute("018fd81d-2c94-7ad0-a4a3-f1edb9d10617", "control-panel-tenants", "Tenants", "/control-panel/tenants", "ControlPanel"),
        CreateRoute("018fd81d-2c94-7ad0-a4a3-f1edb9d10618", "control-panel-stamps", "Stamps", "/control-panel/stamps", "ControlPanel"),
        CreateRoute("018fd81d-2c94-7ad0-a4a3-f1edb9d10619", "admin-org-settings", "Org Settings", "/admin/org-settings", "AdminCenter"),
        CreateRoute("018fd81d-2c94-7ad0-a4a3-f1edb9d10620", "admin-iam", "Identity & Access", "/admin/iam", "AdminCenter"),
        CreateRoute("018fd81d-2c94-7ad0-a4a3-f1edb9d10621", "academic-structure", "Academic Structure", "/academic/structure", "Sidebar"),
        CreateRoute("018fd81d-2c94-7ad0-a4a3-f1edb9d10622", "academic-terms", "Academic Terms", "/academic/terms", "Sidebar"),
        CreateRoute("018fd81d-2c94-7ad0-a4a3-f1edb9d10623", "academic-offerings", "Course Offerings", "/academic/offerings", "Sidebar"),
        CreateRoute("018fd81d-2c94-7ad0-a4a3-f1edb9d10624", "assessment-exams", "Exams", "/assessment/exams", "Sidebar"),
        CreateRoute("018fd81d-2c94-7ad0-a4a3-f1edb9d10625", "intake-batches", "Script Intake", "/intake/batches", "Sidebar"),
        CreateRoute("018fd81d-2c94-7ad0-a4a3-f1edb9d10626", "intake-exceptions", "Intake Exceptions", "/intake/exceptions", "Sidebar"),
        CreateRoute("018fd81d-2c94-7ad0-a4a3-f1edb9d10627", "grading-runs", "Grading", "/grading/runs", "Sidebar"),
        CreateRoute("018fd81d-2c94-7ad0-a4a3-f1edb9d10628", "review-batches", "Review", "/review", "Sidebar"),
        CreateRoute("018fd81d-2c94-7ad0-a4a3-f1edb9d10629", "reporting-marksheets", "Marksheets", "/reporting/marksheets", "Sidebar"),
        CreateRoute("018fd81d-2c94-7ad0-a4a3-f1edb9d10630", "reporting-settings", "Marksheet Settings", "/reporting/settings", "Sidebar")
    ];

    private static PermissionContext CreateContext(string id, string key, string label, string description)
    {
        var item = PermissionContext.Create(key, label, description, "System");
        item.Id = Guid.Parse(id);
        item.TenantId = SeedTenantId;
        item.CreatedAt = SeedCreatedAt;
        return item;
    }

    private static PermissionResource CreateResource(string id, string key, string label, string contextKey, string description)
    {
        var item = PermissionResource.Create(key, label, contextKey, description, "System");
        item.Id = Guid.Parse(id);
        item.TenantId = SeedTenantId;
        item.CreatedAt = SeedCreatedAt;
        return item;
    }

    private static PermissionAction CreateAction(string id, string key, string label, string description)
    {
        var item = PermissionAction.Create(key, label, description, "System");
        item.Id = Guid.Parse(id);
        item.TenantId = SeedTenantId;
        item.CreatedAt = SeedCreatedAt;
        return item;
    }

    private static MenuPlacement CreatePlacement(string id, string key, string label, string description)
    {
        var item = MenuPlacement.Create(key, label, description, "System");
        item.Id = Guid.Parse(id);
        item.TenantId = SeedTenantId;
        item.CreatedAt = SeedCreatedAt;
        return item;
    }

    private static MenuIcon CreateIcon(string id, string key, string label)
    {
        var item = MenuIcon.Create(key, label, "Approved MudBlazor icon key.", "System");
        item.Id = Guid.Parse(id);
        item.TenantId = SeedTenantId;
        item.CreatedAt = SeedCreatedAt;
        return item;
    }

    private static MenuRoute CreateRoute(string id, string key, string label, string url, string placementKey)
    {
        var item = MenuRoute.Create(key, label, url, placementKey, "Approved application route.", "System");
        item.Id = Guid.Parse(id);
        item.TenantId = SeedTenantId;
        item.CreatedAt = SeedCreatedAt;
        return item;
    }
}
