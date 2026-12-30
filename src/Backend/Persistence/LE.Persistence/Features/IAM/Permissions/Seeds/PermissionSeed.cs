using LE.Domain.Features.IAM.Permissions.Entities;

namespace LE.Persistence.Features.IAM.Permissions.Seeds;

internal static class PermissionSeed
{
    private static readonly DateTimeOffset SeedCreatedAt = new(new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc));
    private static readonly Guid SeedTenantId = new("0194f700-0000-7000-8000-000000000001");

    internal static IReadOnlyList<Permission> Items =>
    [
        Create("018fd81d-2c94-7ad0-a4a3-f1edb9b10101", "IAM", "users", "view", "View application users."),
        Create("018fd81d-2c94-7ad0-a4a3-f1edb9b10102", "IAM", "users", "create", "Create application users."),
        Create("018fd81d-2c94-7ad0-a4a3-f1edb9b10103", "IAM", "users", "edit", "Update application users."),
        Create("018fd81d-2c94-7ad0-a4a3-f1edb9b10104", "IAM", "users", "deactivate", "Deactivate application users."),
        Create("018fd81d-2c94-7ad0-a4a3-f1edb9b10105", "IAM", "users", "manage_roles", "Manage user role assignments."),
        Create("018fd81d-2c94-7ad0-a4a3-f1edb9b10106", "IAM", "users", "manage_permissions", "Manage direct user permissions."),
        Create("018fd81d-2c94-7ad0-a4a3-f1edb9b10201", "IAM", "roles", "view", "View platform roles."),
        Create("018fd81d-2c94-7ad0-a4a3-f1edb9b10202", "IAM", "roles", "create", "Create platform roles."),
        Create("018fd81d-2c94-7ad0-a4a3-f1edb9b10203", "IAM", "roles", "edit", "Update platform roles."),
        Create("018fd81d-2c94-7ad0-a4a3-f1edb9b10204", "IAM", "roles", "delete", "Delete platform roles."),
        Create("018fd81d-2c94-7ad0-a4a3-f1edb9b10205", "IAM", "roles", "manage_permissions", "Manage role permission assignments."),












        Create("018fd81d-2c94-7ad0-a4a3-f1edb9b10601", "Platform", "menus", "view", "View menu catalog."),
        Create("018fd81d-2c94-7ad0-a4a3-f1edb9b10602", "Platform", "menus", "create", "Create menu items."),
        Create("018fd81d-2c94-7ad0-a4a3-f1edb9b10603", "Platform", "menus", "edit", "Update menu items."),
        Create("018fd81d-2c94-7ad0-a4a3-f1edb9b10604", "Platform", "menus", "delete", "Delete menu items."),
        Create("018fd81d-2c94-7ad0-a4a3-f1edb9b10701", "Shared", "payments", "view", "View payment history and provider readiness."),
        Create("018fd81d-2c94-7ad0-a4a3-f1edb9b10702", "Shared", "payments", "create", "Initiate payment checkout flows."),
        Create("018fd81d-2c94-7ad0-a4a3-f1edb9b10703", "Shared", "payments", "admin", "Manage M-Pesa payment administration actions."),
        Create("0194f700-0000-7000-8000-000000000092", "Shared", "tasks", "assign", "Assign operational tasks within this workspace."),
        Create("0194f700-0000-7000-8000-0000000001a1", "IAM", "sign_in", "view", "View the Microsoft directories and Google domains bound for sign-in."),
        Create("0194f700-0000-7000-8000-0000000001a2", "IAM", "sign_in", "manage", "Connect and remove Microsoft directories and Google domains for sign-in."),
        Create("018fd81d-2c94-7ad0-a4a3-f1edb9b10301", "IAM", "staff-directory", "search", "Search active workspace users by name or email for pickers."),
        Create("018fd81d-2c94-7ad0-a4a3-f1edb9b10901", "Assessment", "exams", "view", "View exams on offerings you teach, moderate or head."),
        Create("018fd81d-2c94-7ad0-a4a3-f1edb9b10902", "Assessment", "exams", "author", "Set questions and marking schemes as an offering's lead or assistant lecturer."),
        Create("018fd81d-2c94-7ad0-a4a3-f1edb9b10903", "Assessment", "exams", "moderate", "Approve or return exams as an offering's moderator or head of department."),
        Create("018fd81d-2c94-7ad0-a4a3-f1edb9b10904", "Assessment", "exams", "publish", "Publish exams and revise marking schemes as an offering's lead lecturer."),
        Create("018fd81d-2c94-7ad0-a4a3-f1edb9b10905", "Assessment", "exams", "manage-all", "Exams officer: act on every exam in the workspace."),
        Create("018fd81d-2c94-7ad0-a4a3-f1edb9b10a01", "Intake", "intake", "view", "View script batches on offerings you lecture."),
        Create("018fd81d-2c94-7ad0-a4a3-f1edb9b10a02", "Intake", "intake", "upload", "Open batches and upload scripts as an offering's lead or assistant lecturer."),
        Create("018fd81d-2c94-7ad0-a4a3-f1edb9b10a03", "Intake", "intake", "resolve", "Resolve intake exceptions and reprocess scripts on offerings you lecture."),
        Create("018fd81d-2c94-7ad0-a4a3-f1edb9b10a04", "Intake", "intake", "manage-all", "Exams clerk: take in scripts for every offering in the workspace."),
        Create("018fd81d-2c94-7ad0-a4a3-f1edb9b10a05", "Intake", "intake", "windows", "Open, extend and close student submission windows on offerings you lecture."),
        Create("018fd81d-2c94-7ad0-a4a3-f1edb9b10c01", "Submissions", "submissions", "submit", "Student: upload your own scripts while a submission window is open."),
        Create("018fd81d-2c94-7ad0-a4a3-f1edb9b10b01", "Grading", "grading", "view", "View grading runs and script grades on offerings you lecture."),
        Create("018fd81d-2c94-7ad0-a4a3-f1edb9b10b02", "Grading", "grading", "run", "Start, cancel, resume and re-grade on offerings you lecture."),
        Create("018fd81d-2c94-7ad0-a4a3-f1edb9b10b03", "Grading", "grading", "manage-all", "Exams clerk: grade scripts for every offering in the workspace."),
        Create("018fd81d-2c94-7ad0-a4a3-f1edb9b10d01", "Review", "review", "view", "View batches, marks and history on offerings you lecture."),
        Create("018fd81d-2c94-7ad0-a4a3-f1edb9b10d02", "Review", "review", "mark", "Edit, approve and submit marks as an offering's lead or assistant lecturer."),
        Create("018fd81d-2c94-7ad0-a4a3-f1edb9b10d03", "Review", "review", "moderate", "Check, accept or return marks as an offering's moderator or head of department."),
        Create("018fd81d-2c94-7ad0-a4a3-f1edb9b10d04", "Review", "review", "release", "Release final marks to students as an offering's lead lecturer."),
        Create("018fd81d-2c94-7ad0-a4a3-f1edb9b10d05", "Review", "review", "manage-all", "Exams clerk: review marks for every offering and reopen batches."),
        Create("018fd81d-2c94-7ad0-a4a3-f1edb9b10e01", "Reporting", "reporting", "view", "View marksheets on offerings you lecture or departments you head."),
        Create("018fd81d-2c94-7ad0-a4a3-f1edb9b10e02", "Reporting", "reporting", "issue", "Issue marksheets and choose which exams count as an offering's lead lecturer."),
        Create("018fd81d-2c94-7ad0-a4a3-f1edb9b10e03", "Reporting", "reporting", "manage-all", "Exams officer: view and issue marksheets for every offering."),
        Create("018fd81d-2c94-7ad0-a4a3-f1edb9b10e04", "Reporting", "reporting", "settings", "Change CAT and exam weights, and grade scales."),
        Create("018fd81d-2c94-7ad0-a4a3-f1edb9b10801", "AcademicRegistry", "academic-structure", "view", "View faculties, departments, programmes, courses and terms."),
        Create("018fd81d-2c94-7ad0-a4a3-f1edb9b10802", "AcademicRegistry", "academic-structure", "manage", "Manage faculties, departments, programmes, courses and terms."),
        Create("018fd81d-2c94-7ad0-a4a3-f1edb9b10803", "AcademicRegistry", "course-offerings", "view", "View course offerings and their lecturers."),
        Create("018fd81d-2c94-7ad0-a4a3-f1edb9b10804", "AcademicRegistry", "course-offerings", "manage", "Create offerings and assign lecturers."),
        Create("018fd81d-2c94-7ad0-a4a3-f1edb9b10805", "AcademicRegistry", "rosters", "view", "View offering rosters and import history."),
        Create("018fd81d-2c94-7ad0-a4a3-f1edb9b10806", "AcademicRegistry", "rosters", "import", "Enroll, withdraw and import roster students."),
        .. PlatformItems
    ];

    private static IReadOnlyList<Permission> PlatformItems =>
    [
        Create("0194f700-0000-7000-8000-000000000096", "IAM", "tenant-settings", "view", "View workspace organization settings."),
        Create("0194f700-0000-7000-8000-000000000097", "IAM", "tenant-settings", "create", "Create workspace organization settings."),
        Create("0194f700-0000-7000-8000-000000000098", "IAM", "tenant-settings", "update", "Update workspace organization settings."),
        Create("0194f700-0000-7000-8000-000000000099", "IAM", "tenant-settings", "delete", "Delete workspace organization settings."),
        Create("0194f700-0000-7000-8000-000000000094", "ControlPlane", "control_plane", "view_platform_staff", "View platform staff and their access history."),
        Create("0194f700-0000-7000-8000-000000000095", "ControlPlane", "control_plane", "manage_platform_staff", "Manage platform staff membership and operation grants."),
        Create("0194f700-0000-7000-8000-000000000093", "ControlPlane", "control_plane", "manage_tasks", "Assign platform operational tasks."),
        Create("0194f700-0000-7000-8000-0000000001a3", "ControlPlane", "control_plane", "release_sign_in_binding", "Platform operation: release a workspace's sign-in directory binding."),
        Create("0194f700-0000-7000-8000-0000000001b4", "ControlPlane", "control_plane", "view_billing", "Platform operation: view billing accounts, plans and calculated charges."),
        Create("0194f700-0000-7000-8000-0000000001b5", "ControlPlane", "control_plane", "view_billing_margins", "Platform operation: view costs, markups and margins."),
        Create("0194f700-0000-7000-8000-0000000001b6", "ControlPlane", "control_plane", "manage_billing_prices", "Platform operation: manage billing accounts, plans, prices, tax codes and exchange rates."),
        Create("0194f700-0000-7000-8000-0000000001b7", "ControlPlane", "control_plane", "issue_invoices", "Platform operation: approve, issue, credit and send invoices."),
        Create("0194f700-0000-7000-8000-0000000001b8", "ControlPlane", "control_plane", "record_payments", "Platform operation: record and reverse payments and send statements."),
        Create("018fd81d-2c94-7ad0-a4a3-f1edb9b12001", "ControlPlane", "control_plane", "view_tenants", "Platform operation: view tenants."),
        Create("018fd81d-2c94-7ad0-a4a3-f1edb9b12002", "ControlPlane", "control_plane", "create_tenants", "Platform operation: create tenants."),
        Create("018fd81d-2c94-7ad0-a4a3-f1edb9b12003", "ControlPlane", "control_plane", "edit_tenants", "Platform operation: edit tenants."),
        Create("018fd81d-2c94-7ad0-a4a3-f1edb9b12004", "ControlPlane", "control_plane", "manage_tenant_administrators", "Platform operation: manage tenant administrators."),
        Create("018fd81d-2c94-7ad0-a4a3-f1edb9b12005", "ControlPlane", "control_plane", "manage_tenant_lifecycle", "Platform operation: manage tenant lifecycle."),
        Create("018fd81d-2c94-7ad0-a4a3-f1edb9b12006", "ControlPlane", "control_plane", "manage_tenant_modules", "Platform operation: manage tenant modules."),
        Create("018fd81d-2c94-7ad0-a4a3-f1edb9b12007", "ControlPlane", "control_plane", "migrate_tenants", "Platform operation: migrate tenants."),
        Create("018fd81d-2c94-7ad0-a4a3-f1edb9b12008", "ControlPlane", "control_plane", "view_stamps", "Platform operation: view stamps."),
        Create("018fd81d-2c94-7ad0-a4a3-f1edb9b12009", "ControlPlane", "control_plane", "manage_stamps", "Platform operation: manage stamps."),
        Create("018fd81d-2c94-7ad0-a4a3-f1edb9b12010", "ControlPlane", "control_plane", "view_modules", "Platform operation: view modules."),
        Create("018fd81d-2c94-7ad0-a4a3-f1edb9b12011", "ControlPlane", "control_plane", "manage_modules", "Platform operation: manage modules."),
        Create("018fd81d-2c94-7ad0-a4a3-f1edb9b12012", "ControlPlane", "control_plane", "view_audit", "Platform operation: view audit."),
        Create("018fd81d-2c94-7ad0-a4a3-f1edb9b12013", "ControlPlane", "control_plane", "view_support", "Platform operation: view support."),
        Create("018fd81d-2c94-7ad0-a4a3-f1edb9b12014", "ControlPlane", "control_plane", "manage_support", "Platform operation: manage support."),
        Create("018fd81d-2c94-7ad0-a4a3-f1edb9b12015", "ControlPlane", "control_plane", "enter_demo", "Platform operation: enter demo."),
        Create("018fd81d-2c94-7ad0-a4a3-f1edb9b12016", "ControlPlane", "control_plane", "reset_demo", "Platform operation: reset demo."),
        Create("018fd81d-2c94-7ad0-a4a3-f1edb9b12017", "ControlPlane", "control_plane", "view_kyc", "Platform operation: view kyc."),
        Create("018fd81d-2c94-7ad0-a4a3-f1edb9b12018", "ControlPlane", "control_plane", "upload_kyc_documents", "Platform operation: upload kyc documents."),
        Create("018fd81d-2c94-7ad0-a4a3-f1edb9b12019", "ControlPlane", "control_plane", "download_kyc_documents", "Platform operation: download kyc documents."),
        Create("018fd81d-2c94-7ad0-a4a3-f1edb9b12020", "ControlPlane", "control_plane", "review_kyc_documents", "Platform operation: review kyc documents."),
        Create("018fd81d-2c94-7ad0-a4a3-f1edb9b12021", "ControlPlane", "control_plane", "manage_kyc_submissions", "Platform operation: manage kyc submissions."),
        Create("018fd81d-2c94-7ad0-a4a3-f1edb9b12022", "ControlPlane", "control_plane", "approve_kyc", "Platform operation: approve kyc."),
        Create("018fd81d-2c94-7ad0-a4a3-f1edb9b12023", "ControlPlane", "control_plane", "manage_kyc_retention", "Platform operation: manage kyc retention."),
        Create("018fd81d-2c94-7ad0-a4a3-f1edb9b12024", "ControlPlane", "control_plane", "manage_kyc_holds", "Platform operation: manage kyc holds."),
    ];

    internal static string ModuleFor(string resource)
    {
        return resource switch
        {
            "payments" => "payments",
            "academic-structure" or "course-offerings" or "rosters" => "academic-registry",
            "exams" => "assessment",
            "intake" => "intake",
            "grading" => "grading",
            "review" => "review",
            "reporting" => "reporting",
            "submissions" => "submissions",
            _ => "iam"
        };
    }

    private static Permission Create(string id, string context, string resource, string action, string description)
    {
        var permission = Permission.Create(context, resource, action, description, context == "ControlPlane" ? "00000000-0000-0000-0000-000000000001" : "System");
        permission.SetModule(ModuleFor(resource));
        permission.Id = Guid.Parse(id);
        permission.TenantId = SeedTenantId;
        permission.CreatedAt = SeedCreatedAt;
        return permission;
    }
}
