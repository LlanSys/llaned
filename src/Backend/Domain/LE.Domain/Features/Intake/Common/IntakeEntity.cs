using System.Diagnostics.CodeAnalysis;
using LE.Domain.Shared.Contracts.Common;
using LE.Domain.Shared.Entities;

namespace LE.Domain.Features.Intake.Common;

/// <summary>Base for intake records: tenant-scoped, audited and soft deleted.</summary>
public abstract class IntakeEntity : BaseEntity, ISoftDeletable
{
    [SetsRequiredMembers]
    protected IntakeEntity()
    {
        CreatedBy = ICurrentActorProvider.SystemActor;
    }

    public bool IsDeleted
    {
        get; set;
    }
    public DateTimeOffset? DeletedAt
    {
        get; set;
    }
    public string? DeletedBy
    {
        get; set;
    }

    public void MarkAsDeleted(string deletedBy, DateTimeOffset now)
    {
        IsDeleted = true;
        DeletedAt = now;
        DeletedBy = deletedBy;
    }
}
