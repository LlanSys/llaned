using LE.Application.Features.IAM.Users;
using LE.SharedKernel.Features.AcademicRegistry.Offerings.Dtos;
using LE.SharedKernel.Validation.Features.AcademicRegistry.Offerings.Validators;

namespace LE.Tests.Unit.Application.IAM;

public sealed class LecturerInvitationRulesTests
{
    [Theory]
    [InlineData("Lecturer", "assessment-lecturer", true)]
    [InlineData("Custom Marker", null, true)]
    [InlineData("Tenant Administrator", "iam-administrator", false)]
    [InlineData("Any Name", "iam-administrator", false)]
    [InlineData("Student", "student", false)]
    [InlineData("", "assessment-lecturer", false)]
    public void OnlyRolesOtherThanAdministratorAndStudentAreEligible(string name, string? template, bool eligible)
    {
        Assert.Equal(eligible, LecturerInvitationRules.IsEligibleRole(name, template));
    }

    [Theory]
    [InlineData("exams.author", "assessment", false)]
    [InlineData("staff-directory.search", "iam", false)]
    [InlineData("users.manage_roles", "iam", true)]
    [InlineData("control_plane.tenants.manage", "control-plane", true)]
    [InlineData("mystery.permission", null, true)]
    public void IamAndControlPanelPermissionsAreAdministrative(string permission, string? module, bool administrative)
    {
        Assert.Equal(administrative, LecturerInvitationRules.IsAdministrativePermission(permission, module));
    }

    [Fact]
    public void InvitationsNeedNamesAValidEmailAndAKnownRole()
    {
        var validator = new InviteLecturerRequestValidator();
        Assert.True(validator.Validate(new InviteLecturerRequest { FirstName = "Grace", LastName = "Otieno", Email = "grace@uni.test" }).IsValid);
        Assert.False(validator.Validate(new InviteLecturerRequest { FirstName = "", LastName = "Otieno", Email = "grace@uni.test" }).IsValid);
        Assert.False(validator.Validate(new InviteLecturerRequest { FirstName = "Grace", LastName = "Otieno", Email = "not-an-email" }).IsValid);
        Assert.False(validator.Validate(new InviteLecturerRequest
        {
            FirstName = "Grace",
            LastName = "Otieno",
            Email = "grace@uni.test",
            Role = "Dean"
        }).IsValid);
    }
}
