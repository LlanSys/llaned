using System.Diagnostics.CodeAnalysis;
using LE.Domain.Shared.Contracts.Common;
using LE.Domain.Shared.Entities;

namespace LE.Domain.Features.Grading.Common;

/// <summary>Base for grading records: tenant-scoped, audited and soft deleted.</summary>
public abstract class GradingEntity : BaseEntity, ISoftDeletable
{
    [SetsRequiredMembers]
    protected GradingEntity()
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
