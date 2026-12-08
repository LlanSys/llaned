using System.Diagnostics.CodeAnalysis;
using LE.Domain.Shared.Contracts.Common;
using LE.Domain.Shared.Entities;

namespace LE.Domain.Features.Reporting.Common;

/// <summary>Base for reporting records: tenant-scoped, audited and soft deleted.</summary>
public abstract class ReportingEntity : BaseEntity, ISoftDeletable
{
    [SetsRequiredMembers]
    protected ReportingEntity()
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
