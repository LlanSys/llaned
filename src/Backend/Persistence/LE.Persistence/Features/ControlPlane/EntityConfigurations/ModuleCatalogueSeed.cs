using LE.Domain.Features.ControlPlane.Modules.Entities;
using LE.Persistence.Features.IAM.Menus.Seeds;
using LE.Persistence.Features.IAM.Permissions.Seeds;
namespace LE.Persistence.Features.ControlPlane.EntityConfigurations;

internal static class ModuleCatalogueSeed
{
    public static IReadOnlyList<ModuleCatalogueEntry> Entries
    {
        get
        {
            var menus = MenuItemSeed.Items.Where(x => !x.Url.StartsWith("/control-panel", StringComparison.OrdinalIgnoreCase) && x.Placement != "ControlPanel").ToArray();
            var entries = menus.Select(x => new ModuleCatalogueEntry
            {
                Id = x.Id,
                Key = x.Key,
                ModuleKey = x.Url is "/admin/menus" or "/admin/access-catalog" or "/admin/iam" ? "iam" : x.RequiredModule ?? "core",
                Title = x.Key == "admin-menus" ? "Navigation" : x.Title,
                Kind = ModuleCatalogueKind.Page,
                Path = x.Url,
                Icon = x.Icon,
                Placement = x.Placement,
                ParentKey = x.ParentId is { } parent ? menus.FirstOrDefault(y => y.Id == parent)?.Key : null,
                DisplayOrder = x.DisplayOrder,
                ShowInNavigation = true,
                PermissionKeys = x.RequiredPermissionKey is { } permission ? [permission] : [],
                CreatedBy = "System",
                CreatedAt = new DateTimeOffset(2026, 1, 1, 0, 0, 0, TimeSpan.Zero)
            }).ToList();

            entries.AddRange(PermissionSeed.Items.Where(x => !x.Key.StartsWith("control_plane.", StringComparison.OrdinalIgnoreCase)).Select(x => new ModuleCatalogueEntry
            {
                Id = x.Id,
                Key = x.Key,
                Title = x.Description,
                Kind = ModuleCatalogueKind.Permission,
                ModuleKey = PermissionSeed.ModuleFor(x.Resource),
                ShowInNavigation = false,
                CreatedBy = "System",
                CreatedAt = new DateTimeOffset(2026, 1, 1, 0, 0, 0, TimeSpan.Zero)
            }));

            entries.Add(new ModuleCatalogueEntry { Id = Guid.Parse("0194f700-0000-7000-8000-000000000024"), ModuleKey = "iam", Key = "support-access", Title = "Support access", Kind = ModuleCatalogueKind.Page, Path = "/admin/support", Placement = "AdminCenter", ParentKey = "admin-center", DisplayOrder = 90, Icon = "SupportAgent", PermissionKeys = ["support.approve"], CreatedBy = "System", CreatedAt = new DateTimeOffset(2026, 1, 1, 0, 0, 0, TimeSpan.Zero) });
            entries.Add(new ModuleCatalogueEntry { Id = Guid.Parse("0194f700-0000-7000-8000-0000000001a4"), ModuleKey = "iam", Key = "sign-in-directories", Title = "Sign-In Directories", Kind = ModuleCatalogueKind.Page, Path = "/admin/sign-in", Placement = "AdminCenter", ParentKey = "admin-center", DisplayOrder = 95, Icon = "Login", PermissionKeys = ["sign_in.view"], CreatedBy = "System", CreatedAt = new DateTimeOffset(2026, 1, 1, 0, 0, 0, TimeSpan.Zero) });
            entries.Add(new ModuleCatalogueEntry { Id = Guid.Parse("0194f700-0000-7000-8000-000000000023"), ModuleKey = "iam", Key = "support.approve", Title = "Approve and revoke customer support", Kind = ModuleCatalogueKind.Permission, ShowInNavigation = false, CreatedBy = "System", CreatedAt = new DateTimeOffset(2026, 1, 1, 0, 0, 0, TimeSpan.Zero) });
            entries.Add(new ModuleCatalogueEntry { Id = Guid.Parse("0194f700-0000-7000-8000-000000000091"), ModuleKey = "core", Key = "work-tasks", Title = "Tasks", Kind = ModuleCatalogueKind.Page, Path = "/tasks", ShowInNavigation = false, CreatedBy = "System", CreatedAt = new DateTimeOffset(2026, 1, 1, 0, 0, 0, TimeSpan.Zero) });
            entries.Add(new ModuleCatalogueEntry { Id = Guid.Parse("0194f700-0000-7000-8000-0000000000a1"), ModuleKey = "academic-registry", Key = "academic-rosters", Title = "Rosters", Kind = ModuleCatalogueKind.Page, Path = "/academic/rosters", ShowInNavigation = false, PermissionKeys = ["rosters.view"], CreatedBy = "System", CreatedAt = new DateTimeOffset(2026, 1, 1, 0, 0, 0, TimeSpan.Zero) });
            entries.Add(new ModuleCatalogueEntry { Id = Guid.Parse("0194f700-0000-7000-8000-0000000000a2"), ModuleKey = "academic-registry", Key = "academic-registrar", Title = "Academic Registrar", Kind = ModuleCatalogueKind.RoleTemplate, ShowInNavigation = false, PermissionKeys = ["academic-structure.view", "academic-structure.manage", "course-offerings.view", "course-offerings.manage", "rosters.view", "rosters.import", "staff-directory.search"], CreatedBy = "System", CreatedAt = new DateTimeOffset(2026, 1, 1, 0, 0, 0, TimeSpan.Zero) });
            entries.Add(new ModuleCatalogueEntry { Id = Guid.Parse("0194f700-0000-7000-8000-0000000000b1"), ModuleKey = "assessment", Key = "assessment-lecturer", Title = "Lecturer", Kind = ModuleCatalogueKind.RoleTemplate, ShowInNavigation = false, PermissionKeys = ["exams.view", "exams.author", "exams.moderate", "exams.publish", "course-offerings.view", "staff-directory.search"], CreatedBy = "System", CreatedAt = new DateTimeOffset(2026, 1, 1, 0, 0, 0, TimeSpan.Zero) });
            entries.Add(new ModuleCatalogueEntry { Id = Guid.Parse("0194f700-0000-7000-8000-0000000000b2"), ModuleKey = "assessment", Key = "assessment-exams-officer", Title = "Exams Officer", Kind = ModuleCatalogueKind.RoleTemplate, ShowInNavigation = false, PermissionKeys = ["exams.view", "exams.author", "exams.moderate", "exams.publish", "exams.manage-all", "reporting.view", "reporting.issue", "reporting.manage-all", "reporting.settings", "course-offerings.view", "rosters.view", "staff-directory.search"], CreatedBy = "System", CreatedAt = new DateTimeOffset(2026, 1, 1, 0, 0, 0, TimeSpan.Zero) });
            entries.Add(new ModuleCatalogueEntry { Id = Guid.Parse("0194f700-0000-7000-8000-0000000000c1"), ModuleKey = "intake", Key = "intake-lecturer", Title = "Intake Lecturer", Kind = ModuleCatalogueKind.RoleTemplate, ShowInNavigation = false, PermissionKeys = ["intake.view", "intake.upload", "intake.resolve", "intake.windows", "course-offerings.view"], CreatedBy = "System", CreatedAt = new DateTimeOffset(2026, 1, 1, 0, 0, 0, TimeSpan.Zero) });
            entries.Add(new ModuleCatalogueEntry { Id = Guid.Parse("0194f700-0000-7000-8000-0000000000c2"), ModuleKey = "intake", Key = "intake-exams-clerk", Title = "Exams Clerk", Kind = ModuleCatalogueKind.RoleTemplate, ShowInNavigation = false, PermissionKeys = ["intake.view", "intake.upload", "intake.resolve", "intake.manage-all", "intake.windows", "grading.view", "grading.run", "grading.manage-all", "review.view", "review.mark", "review.moderate", "review.release", "review.manage-all", "reporting.view", "reporting.issue", "reporting.manage-all", "reporting.settings", "course-offerings.view", "rosters.view"], CreatedBy = "System", CreatedAt = new DateTimeOffset(2026, 1, 1, 0, 0, 0, TimeSpan.Zero) });
            entries.Add(new ModuleCatalogueEntry { Id = Guid.Parse("0194f700-0000-7000-8000-0000000000d1"), ModuleKey = "grading", Key = "grading-lecturer", Title = "Grading Lecturer", Kind = ModuleCatalogueKind.RoleTemplate, ShowInNavigation = false, PermissionKeys = ["grading.view", "grading.run", "course-offerings.view"], CreatedBy = "System", CreatedAt = new DateTimeOffset(2026, 1, 1, 0, 0, 0, TimeSpan.Zero) });
            entries.Add(new ModuleCatalogueEntry { Id = Guid.Parse("0194f700-0000-7000-8000-0000000000f1"), ModuleKey = "review", Key = "review-lecturer", Title = "Review Lecturer", Kind = ModuleCatalogueKind.RoleTemplate, ShowInNavigation = false, PermissionKeys = ["review.view", "review.mark", "review.release", "course-offerings.view"], CreatedBy = "System", CreatedAt = new DateTimeOffset(2026, 1, 1, 0, 0, 0, TimeSpan.Zero) });
            entries.Add(new ModuleCatalogueEntry { Id = Guid.Parse("0194f700-0000-7000-8000-0000000000f2"), ModuleKey = "review", Key = "review-moderator", Title = "Review Moderator", Kind = ModuleCatalogueKind.RoleTemplate, ShowInNavigation = false, PermissionKeys = ["review.view", "review.moderate", "course-offerings.view"], CreatedBy = "System", CreatedAt = new DateTimeOffset(2026, 1, 1, 0, 0, 0, TimeSpan.Zero) });
            entries.Add(new ModuleCatalogueEntry { Id = Guid.Parse("0194f700-0000-7000-8000-0000000000f3"), ModuleKey = "reporting", Key = "reporting-lecturer", Title = "Marksheet Lecturer", Kind = ModuleCatalogueKind.RoleTemplate, ShowInNavigation = false, PermissionKeys = ["reporting.view", "reporting.issue", "course-offerings.view"], CreatedBy = "System", CreatedAt = new DateTimeOffset(2026, 1, 1, 0, 0, 0, TimeSpan.Zero) });
            entries.Add(new ModuleCatalogueEntry { Id = Guid.Parse("0194f700-0000-7000-8000-0000000000e1"), ModuleKey = "submissions", Key = "student-home", Title = "My Exams", Kind = ModuleCatalogueKind.Page, Path = "/student", ShowInNavigation = false, PermissionKeys = ["submissions.submit"], CreatedBy = "System", CreatedAt = new DateTimeOffset(2026, 1, 1, 0, 0, 0, TimeSpan.Zero) });

            // Applied automatically to student accounts at sign-in; never offered to administrators (see ApplyRoleTemplateHandler).
            entries.Add(new ModuleCatalogueEntry { Id = Guid.Parse("0194f700-0000-7000-8000-0000000000e2"), ModuleKey = "submissions", Key = "student", Title = "Student", Kind = ModuleCatalogueKind.RoleTemplate, ShowInNavigation = false, PermissionKeys = ["submissions.submit"], CreatedBy = "System", CreatedAt = new DateTimeOffset(2026, 1, 1, 0, 0, 0, TimeSpan.Zero) });
            entries.Add(new ModuleCatalogueEntry { Id = Guid.Parse("0194f700-0000-7000-8000-000000000021"), ModuleKey = "iam", Key = "iam-administrator", Title = "Tenant Administrator", Kind = ModuleCatalogueKind.RoleTemplate, ShowInNavigation = false, PermissionKeys = entries.Where(x => x.Kind == ModuleCatalogueKind.Permission && x.ModuleKey == "iam").Select(x => x.Key).ToArray(), CreatedBy = "System", CreatedAt = new DateTimeOffset(2026, 1, 1, 0, 0, 0, TimeSpan.Zero) });
            entries.Add(new ModuleCatalogueEntry { Id = Guid.Parse("0194f700-0000-7000-8000-000000000022"), ModuleKey = "payments", Key = "payments-viewer", Title = "Payments Viewer", Kind = ModuleCatalogueKind.RoleTemplate, ShowInNavigation = false, PermissionKeys = ["payments.view"], CreatedBy = "System", CreatedAt = new DateTimeOffset(2026, 1, 1, 0, 0, 0, TimeSpan.Zero) });
            return entries;
        }
    }
}
