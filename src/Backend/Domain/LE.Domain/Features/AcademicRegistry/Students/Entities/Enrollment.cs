using System.Diagnostics.CodeAnalysis;
using LE.Domain.Features.AcademicRegistry.Common;
using LE.Domain.Features.AcademicRegistry.Students.Enums;
using LE.Domain.Shared.Contracts.Common;

namespace LE.Domain.Features.AcademicRegistry.Students.Entities;

/// <summary>A student on an offering roster. Unique per (offering, student).</summary>
public class Enrollment : ArchivableAcademicEntity
{
    public Guid OfferingId { get; private set; }
    public Guid StudentId { get; private set; }
    public EnrollmentStatus Status { get; private set; }

    protected Enrollment()
    {
    }

    [SetsRequiredMembers]
    private Enrollment(Guid offeringId, Guid studentId)
    {
        OfferingId = offeringId;
        StudentId = studentId;
        Status = EnrollmentStatus.Active;
        CreatedBy = ICurrentActorProvider.SystemActor;
    }

    public static Enrollment Create(Guid offeringId, Guid studentId)
    {
        AcademicReference.RequireId(offeringId, "Choose an offering.");
        AcademicReference.RequireId(studentId, "Choose a student.");
        return new Enrollment(offeringId, studentId);
    }

    public void Withdraw()
    {
        if (Status == EnrollmentStatus.Withdrawn)
        {
            throw new AcademicRuleException("This student has already withdrawn.");
        }

        Status = EnrollmentStatus.Withdrawn;
    }

    /// <summary>Re-activates a withdrawn enrollment. Returns false when it was already active.</summary>
    public bool Reinstate()
    {
        if (Status == EnrollmentStatus.Active)
        {
            return false;
        }

        Status = EnrollmentStatus.Active;
        return true;
    }
}
