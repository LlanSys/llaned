using LE.SharedKernel.Features.IAM.Menus;

namespace LE.Tests.Unit;

public sealed class AdministrationPageAccessTests
{
    [Theory]
    [InlineData("/admin/menus", "users.view", false)]
    [InlineData("/admin/access-catalog", "roles.view", false)]
    [InlineData("/admin/menus", "menus.view", true)]
    [InlineData("/admin/org-settings", "tenant-settings.view", true)]
    [InlineData("/admin/org-settings", "users.view", false)]
    [InlineData("/admin/iam", "users.view", true)]
    [InlineData("/admin/iam", "roles.view", true)]
    [InlineData("/admin/iam", "roles.manage_permissions", true)]
    [InlineData("/admin/iam", "users.edit", false)]
    [InlineData("/admin", "control_plane.view_kyc", false)]
    [InlineData("/admin/support", "support.approve", true)]
    [InlineData("/admin/sign-in", "sign_in.view", true)]
    [InlineData("/admin/sign-in", "sign_in.manage", false)]
    [InlineData("/admin/sign-in", "users.view", false)]
    [InlineData("/admin", "sign_in.view", true)]
    [InlineData("/academic/structure", "academic-structure.view", true)]
    [InlineData("/academic/terms", "course-offerings.view", false)]
    [InlineData("/academic/offerings", "course-offerings.view", true)]
    [InlineData("/academic/rosters", "course-offerings.view", false)]
    [InlineData("/academic/rosters", "rosters.view", true)]
    public void ShippedPagesRequireAnImplementedReadOperation(string path, string permission, bool allowed)
    {
        Assert.Equal(allowed, AdministrationPageAccess.CanOpen(path, [permission]));
    }
}
