using System.Diagnostics.CodeAnalysis;
using LE.Domain.Features.AcademicRegistry.Common;
using LE.Domain.Features.AcademicRegistry.Offerings.Enums;
using LE.Domain.Shared.Contracts.Common;

namespace LE.Domain.Features.AcademicRegistry.Offerings.Entities;

/// <summary>Links an IAM user (by identifier only) to a course offering.</summary>
public class OfferingLecturer : ArchivableAcademicEntity
{
    public Guid OfferingId { get; private set; }
    public string UserId { get; private set; } = string.Empty;
    public LecturerRole Role { get; private set; }

    protected OfferingLecturer()
    {
    }

    [SetsRequiredMembers]
    internal OfferingLecturer(Guid offeringId, string userId, LecturerRole role)
    {
        OfferingId = offeringId;
        UserId = userId;
        Role = role;
        CreatedBy = ICurrentActorProvider.SystemActor;
    }

    internal void ChangeRole(LecturerRole role)
    {
        Role = role;
    }
}
