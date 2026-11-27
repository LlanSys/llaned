using System.Diagnostics.CodeAnalysis;
using LE.Domain.Features.AcademicRegistry.Common;
using LE.Domain.Shared.Contracts.Common;

namespace LE.Domain.Features.AcademicRegistry.Faculties.Entities;

public class Faculty : ArchivableAcademicEntity
{
    public const int NameMaxLength = 200;

    public string Code { get; private set; } = string.Empty;
    public string Name { get; private set; } = string.Empty;

    protected Faculty()
    {
    }

    [SetsRequiredMembers]
    private Faculty(string code, string name)
    {
        Code = code;
        Name = name;
        CreatedBy = ICurrentActorProvider.SystemActor;
    }

    public static Faculty Create(string code, string name)
    {
        return new Faculty(AcademicCode.Require(code, "Faculty code"),
            AcademicCode.RequireText(name, "Faculty name", NameMaxLength));
    }

    public void Update(string code, string name)
    {
        Code = AcademicCode.Require(code, "Faculty code");
        Name = AcademicCode.RequireText(name, "Faculty name", NameMaxLength);
    }
}
