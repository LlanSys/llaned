using System.Diagnostics.CodeAnalysis;
using LE.Domain.Shared.Contracts.Common;
using LE.Domain.Shared.Entities;

namespace LE.Domain.Features.Review.Common;

/// <summary>Base for review records: tenant-scoped, audited and soft deleted.</summary>
public abstract class ReviewEntity : BaseEntity, ISoftDeletable
{
    [SetsRequiredMembers]
    protected ReviewEntity()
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
