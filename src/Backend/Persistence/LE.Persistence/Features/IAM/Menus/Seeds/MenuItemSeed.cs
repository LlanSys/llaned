using LE.Domain.Features.IAM.Menus.Entities;

namespace LE.Persistence.Features.IAM.Menus.Seeds;

internal static class MenuItemSeed
{
    private static readonly DateTimeOffset SeedCreatedAt = new(new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc));
    private static readonly Guid SeedTenantId = new("0194f700-0000-7000-8000-000000000001");

    private static readonly Guid DashboardId = Guid.Parse("018fd81d-2c94-7ad0-a4a3-f1edb9c10101");
    private static readonly Guid AdminId = Guid.Parse("018fd81d-2c94-7ad0-a4a3-f1edb9c10201");
    private static readonly Guid ControlPanelId = Guid.Parse("018fd81d-2c94-7ad0-a4a3-f1edb9c10501");
    private static readonly Guid OverviewId = Guid.Parse("018fd81d-2c94-7ad0-a4a3-f1edb9c10301");

    internal static IReadOnlyList<MenuItem> Items =>
    [
        Create(OverviewId, null, "solution-overview", "Solution Overview", "Architecture and solution overview.", "/overview", "AutoStories", "Sidebar", null, "Showcase", 1),
        Create(DashboardId, null, "dashboard", "Dashboard", "Operations dashboard.", "/dashboard", "Dashboard", "Sidebar", null, "Core", 2),
        Create(AdminId, null, "admin-center", "Admin Center", "Administrative workspace.", "/admin", "AdminPanelSettings", "Sidebar", null, "Core", 3),
        Create(ControlPanelId, null, "control-panel", "Control Panel", "Platform management.", "/control-panel", "Dns", "Sidebar", null, null, 4),
        Create("018fd81d-2c94-7ad0-a4a3-f1edb9c30101", ControlPanelId, "control-panel-tenants", "Tenants", "Manage SaaS tenants.", "/control-panel/tenants", "Business", "ControlPanel", "control_plane.view_tenants", null, 10),
        Create("018fd81d-2c94-7ad0-a4a3-f1edb9c30102", ControlPanelId, "control-panel-stamps", "Stamps", "Deployment stamps.", "/control-panel/stamps", "Dns", "ControlPanel", "control_plane.view_stamps", null, 20),

        Create("018fd81d-2c94-7ad0-a4a3-f1edb9c10401", null, "features", "Payments", "Payment history and checkout.", "/payments", "CreditCard", "Sidebar", "payments.view", "Payments", 4),
        Create("018fd81d-2c94-7ad0-a4a3-f1edb9c10601", null, "academic-structure", "Academic Structure", "Faculties, departments, programmes and courses.", "/academic/structure", "School", "Sidebar", "academic-structure.view", "academic-registry", 5),
        Create("018fd81d-2c94-7ad0-a4a3-f1edb9c10602", null, "academic-terms", "Academic Terms", "Semesters, trimesters and terms.", "/academic/terms", "CalendarMonth", "Sidebar", "academic-structure.view", "academic-registry", 6),
        Create("018fd81d-2c94-7ad0-a4a3-f1edb9c10603", null, "academic-offerings", "Course Offerings", "Courses taught each term, lecturers and rosters.", "/academic/offerings", "Class", "Sidebar", "course-offerings.view", "academic-registry", 7),
        Create("018fd81d-2c94-7ad0-a4a3-f1edb9c10701", null, "assessment-exams", "Exams", "Exams, marking schemes, moderation and booklets.", "/assessment/exams", "Quiz", "Sidebar", "exams.view", "assessment", 8),
        Create("018fd81d-2c94-7ad0-a4a3-f1edb9c10801", null, "intake-batches", "Script Intake", "Upload completed scripts, match them to students and read their answers.", "/intake/batches", "DocumentScanner", "Sidebar", "intake.view", "intake", 9),
        Create("018fd81d-2c94-7ad0-a4a3-f1edb9c10802", null, "intake-exceptions", "Intake Exceptions", "Scripts that need a person: unreadable codes, unknown students and uncertain answers.", "/intake/exceptions", "ReportProblem", "Sidebar", "intake.view", "intake", 10),
        Create("018fd81d-2c94-7ad0-a4a3-f1edb9c10901", null, "grading-runs", "Grading", "Grading runs: marks, review flags, cost and audit for each batch.", "/grading/runs", "Grading", "Sidebar", "grading.view", "grading", 11),
        Create("018fd81d-2c94-7ad0-a4a3-f1edb9c10a01", null, "review-batches", "Review", "Review, moderate and release marks for each graded batch.", "/review", "RateReview", "Sidebar", "review.view", "review", 12),
        Create("018fd81d-2c94-7ad0-a4a3-f1edb9c10b01", null, "reporting-marksheets", "Marksheets", "Course results, marksheets and files for the university system.", "/reporting/marksheets", "Assignment", "Sidebar", "reporting.view", "reporting", 13),
        Create("018fd81d-2c94-7ad0-a4a3-f1edb9c10b02", null, "reporting-settings", "Marksheet Settings", "CAT and exam weights, and grade scales.", "/reporting/settings", "Tune", "Sidebar", "reporting.settings", "reporting", 14),
        Create("018fd81d-2c94-7ad0-a4a3-f1edb9c10402", Guid.Parse("018fd81d-2c94-7ad0-a4a3-f1edb9c10401"), "features-payments", "Payments", "Test card and mobile-money payment flows.", "/payments", "CreditCard", "Features", "payments.view", "Payments", 10),



        Create("018fd81d-2c94-7ad0-a4a3-f1edb9c20104", AdminId, "admin-menus", "Menus", "Navigation catalog and menu visibility.", "/admin/menus", "MenuOpen", "AdminCenter", null, "Core", 40),
        Create("018fd81d-2c94-7ad0-a4a3-f1edb9c20107", AdminId, "admin-org-settings", "Org Settings", "Tenant-specific configuration surface.", "/admin/org-settings", "Settings", "AdminCenter", null, "Core", 50),
        Create("018fd81d-2c94-7ad0-a4a3-f1edb9c20111", AdminId, "admin-iam", "Identity & Access", "Manage users, roles, permissions, and trusted devices.", "/admin/iam", "Group", "AdminCenter", null, "IAM", 60),
        Create("018fd81d-2c94-7ad0-a4a3-f1edb9c20110", AdminId, "admin-access-catalog", "Access Catalog", "Source-of-truth permission and menu reference data.", "/admin/access-catalog", "LockPerson", "AdminCenter", null, "IAM", 70)
    ];

    private static MenuItem Create(string id, Guid? parentId, string key, string title, string description, string url, string icon, string placement, string? requiredPermissionKey, string? requiredModule, int displayOrder)
    {
        return Create(Guid.Parse(id), parentId, key, title, description, url, icon, placement, requiredPermissionKey, requiredModule, displayOrder);
    }

    private static MenuItem Create(Guid id, Guid? parentId, string key, string title, string description, string url, string icon, string placement, string? requiredPermissionKey, string? requiredModule, int displayOrder)
    {
        var menu = MenuItem.Create(parentId, key, title, description, url, icon, placement, requiredPermissionKey, requiredModule, displayOrder, "System");
        menu.Id = id;
        menu.TenantId = SeedTenantId;
        menu.CreatedAt = SeedCreatedAt;
        return menu;
    }
}
