using System.Diagnostics.CodeAnalysis;
using LE.Domain.Features.AcademicRegistry.Common;
using LE.Domain.Features.AcademicRegistry.Programmes.Enums;
using LE.Domain.Shared.Contracts.Common;

namespace LE.Domain.Features.AcademicRegistry.Programmes.Entities;

public class Programme : ArchivableAcademicEntity
{
    public const int NameMaxLength = 200;
    public const int MaxDurationTerms = 24;

    public Guid DepartmentId { get; private set; }
    public string Code { get; private set; } = string.Empty;
    public string Name { get; private set; } = string.Empty;
    public ProgrammeLevel Level { get; private set; }
    public int DurationTerms { get; private set; }

    protected Programme()
    {
    }

    [SetsRequiredMembers]
    private Programme(Guid departmentId, string code, string name, ProgrammeLevel level, int durationTerms)
    {
        DepartmentId = departmentId;
        Code = code;
        Name = name;
        Level = level;
        DurationTerms = durationTerms;
        CreatedBy = ICurrentActorProvider.SystemActor;
    }

    public static Programme Create(Guid departmentId, string code, string name, ProgrammeLevel level, int durationTerms)
    {
        Validate(departmentId, level, durationTerms);
        return new Programme(departmentId, AcademicCode.Require(code, "Programme code"),
            AcademicCode.RequireText(name, "Programme name", NameMaxLength), level, durationTerms);
    }

    public void Update(Guid departmentId, string code, string name, ProgrammeLevel level, int durationTerms)
    {
        Validate(departmentId, level, durationTerms);
        DepartmentId = departmentId;
        Code = AcademicCode.Require(code, "Programme code");
        Name = AcademicCode.RequireText(name, "Programme name", NameMaxLength);
        Level = level;
        DurationTerms = durationTerms;
    }

    private static void Validate(Guid departmentId, ProgrammeLevel level, int durationTerms)
    {
        AcademicReference.RequireId(departmentId, "Choose a department.");

        if (!Enum.IsDefined(level))
        {
            throw new AcademicRuleException("Choose a supported programme level.");
        }

        if (durationTerms < 1 || durationTerms > MaxDurationTerms)
        {
            throw new AcademicRuleException($"Programme duration must be between 1 and {MaxDurationTerms} terms.");
        }
    }
}
