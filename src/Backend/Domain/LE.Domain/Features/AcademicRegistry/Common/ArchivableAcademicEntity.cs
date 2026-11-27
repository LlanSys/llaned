using LE.Domain.Shared.Contracts.Common;
using LE.Domain.Shared.Entities;

namespace LE.Domain.Features.AcademicRegistry.Common;

/// <summary>Base for registry records that are archived (soft deleted) rather than removed.</summary>
public abstract class ArchivableAcademicEntity : BaseEntity, ISoftDeletable
{
    public bool IsDeleted { get; set; }
    public DateTimeOffset? DeletedAt { get; set; }
    public string? DeletedBy { get; set; }

    public void MarkAsDeleted(string deletedBy, DateTimeOffset now)
    {
        IsDeleted = true;
        DeletedAt = now;
        DeletedBy = deletedBy;
    }
}
