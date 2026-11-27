using System.Diagnostics.CodeAnalysis;
using LE.Domain.Features.AcademicRegistry.Common;
using LE.Domain.Shared.Contracts.Common;

namespace LE.Domain.Features.AcademicRegistry.Courses.Entities;

/// <summary>A taught unit, for example CSC 301. Codes are unique per workspace after normalisation.</summary>
public class Course : ArchivableAcademicEntity
{
    public const int TitleMaxLength = 200;
    public const int MaxCreditHours = 60;

    public Guid DepartmentId { get; private set; }
    public string Code { get; private set; } = string.Empty;
    public string Title { get; private set; } = string.Empty;
    public int CreditHours { get; private set; }

    protected Course()
    {
    }

    [SetsRequiredMembers]
    private Course(Guid departmentId, string code, string title, int creditHours)
    {
        DepartmentId = departmentId;
        Code = code;
        Title = title;
        CreditHours = creditHours;
        CreatedBy = ICurrentActorProvider.SystemActor;
    }

    public static Course Create(Guid departmentId, string code, string title, int creditHours)
    {
        Validate(departmentId, creditHours);
        return new Course(departmentId, AcademicCode.Require(code, "Course code"),
            AcademicCode.RequireText(title, "Course title", TitleMaxLength), creditHours);
    }

    public void Update(Guid departmentId, string code, string title, int creditHours)
    {
        Validate(departmentId, creditHours);
        DepartmentId = departmentId;
        Code = AcademicCode.Require(code, "Course code");
        Title = AcademicCode.RequireText(title, "Course title", TitleMaxLength);
        CreditHours = creditHours;
    }

    private static void Validate(Guid departmentId, int creditHours)
    {
        AcademicReference.RequireId(departmentId, "Choose a department.");

        if (creditHours < 0 || creditHours > MaxCreditHours)
        {
            throw new AcademicRuleException($"Credit hours must be between 0 and {MaxCreditHours}.");
        }
    }
}
