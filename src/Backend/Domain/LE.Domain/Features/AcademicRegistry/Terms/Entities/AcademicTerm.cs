using System.Diagnostics.CodeAnalysis;
using LE.Domain.Features.AcademicRegistry.Common;
using LE.Domain.Features.AcademicRegistry.Terms.Enums;
using LE.Domain.Shared.Contracts.Common;

namespace LE.Domain.Features.AcademicRegistry.Terms.Entities;

/// <summary>A teaching period. Active terms never overlap; a closed term is read-only.</summary>
public class AcademicTerm : ArchivableAcademicEntity
{
    public const int NameMaxLength = 120;

    public string Name { get; private set; } = string.Empty;
    public TermKind Kind { get; private set; }
    public DateOnly StartsOn { get; private set; }
    public DateOnly EndsOn { get; private set; }
    public TermStatus Status { get; private set; }

    protected AcademicTerm()
    {
    }

    [SetsRequiredMembers]
    private AcademicTerm(string name, TermKind kind, DateOnly startsOn, DateOnly endsOn)
    {
        Name = name;
        Kind = kind;
        StartsOn = startsOn;
        EndsOn = endsOn;
        Status = TermStatus.Planned;
        CreatedBy = ICurrentActorProvider.SystemActor;
    }

    public static AcademicTerm Create(string name, TermKind kind, DateOnly startsOn, DateOnly endsOn)
    {
        Validate(kind, startsOn, endsOn);
        return new AcademicTerm(AcademicCode.RequireText(name, "Term name", NameMaxLength), kind, startsOn, endsOn);
    }

    public void Update(string name, TermKind kind, DateOnly startsOn, DateOnly endsOn)
    {
        EnsureOpen();
        Validate(kind, startsOn, endsOn);
        Name = AcademicCode.RequireText(name, "Term name", NameMaxLength);
        Kind = kind;
        StartsOn = startsOn;
        EndsOn = endsOn;
    }

    public bool Overlaps(DateOnly startsOn, DateOnly endsOn)
    {
        return StartsOn <= endsOn && startsOn <= EndsOn;
    }

    /// <summary>Activates the term. The caller confirms that no other active term overlaps it.</summary>
    public void Activate(bool overlapsAnotherActiveTerm)
    {
        if (Status != TermStatus.Planned)
        {
            throw new AcademicRuleException("Only a planned term can be activated.");
        }

        if (overlapsAnotherActiveTerm)
        {
            throw new AcademicRuleException("Another active term overlaps these dates.");
        }

        Status = TermStatus.Active;
    }

    public void Close()
    {
        if (Status != TermStatus.Active)
        {
            throw new AcademicRuleException("Only an active term can be closed.");
        }

        Status = TermStatus.Closed;
    }

    public void EnsureOpen()
    {
        if (Status == TermStatus.Closed)
        {
            throw new AcademicRuleException("This term is closed and can no longer be changed.");
        }
    }

    private static void Validate(TermKind kind, DateOnly startsOn, DateOnly endsOn)
    {
        if (!Enum.IsDefined(kind))
        {
            throw new AcademicRuleException("Choose a supported term kind.");
        }

        if (endsOn <= startsOn)
        {
            throw new AcademicRuleException("The term must end after it starts.");
        }
    }
}
