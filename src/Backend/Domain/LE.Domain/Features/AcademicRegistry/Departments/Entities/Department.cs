using System.Diagnostics.CodeAnalysis;
using LE.Domain.Features.AcademicRegistry.Common;
using LE.Domain.Shared.Contracts.Common;

namespace LE.Domain.Features.AcademicRegistry.Departments.Entities;

public class Department : ArchivableAcademicEntity
{
    public const int NameMaxLength = 200;

    public Guid FacultyId { get; private set; }
    public string Code { get; private set; } = string.Empty;
    public string Name { get; private set; } = string.Empty;

    /// <summary>IAM user identifier of the head of department. IAM owns the account; this is a reference only.</summary>
    public string? HeadOfDepartmentUserId { get; private set; }

    protected Department()
    {
    }

    [SetsRequiredMembers]
    private Department(Guid facultyId, string code, string name, string? headOfDepartmentUserId)
    {
        FacultyId = facultyId;
        Code = code;
        Name = name;
        HeadOfDepartmentUserId = headOfDepartmentUserId;
        CreatedBy = ICurrentActorProvider.SystemActor;
    }

    public static Department Create(Guid facultyId, string code, string name, string? headOfDepartmentUserId)
    {
        AcademicReference.RequireId(facultyId, "Choose a faculty.");
        return new Department(facultyId, AcademicCode.Require(code, "Department code"),
            AcademicCode.RequireText(name, "Department name", NameMaxLength),
            AcademicReference.OptionalUserId(headOfDepartmentUserId));
    }

    public void Update(Guid facultyId, string code, string name, string? headOfDepartmentUserId)
    {
        AcademicReference.RequireId(facultyId, "Choose a faculty.");
        FacultyId = facultyId;
        Code = AcademicCode.Require(code, "Department code");
        Name = AcademicCode.RequireText(name, "Department name", NameMaxLength);
        HeadOfDepartmentUserId = AcademicReference.OptionalUserId(headOfDepartmentUserId);
    }
}
