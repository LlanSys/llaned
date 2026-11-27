using System.Diagnostics.CodeAnalysis;
using LE.Domain.Features.AcademicRegistry.Common;
using LE.Domain.Features.AcademicRegistry.Offerings.Enums;
using LE.Domain.Features.AcademicRegistry.Offerings.Events;
using LE.Domain.Shared.Contracts.Common;

namespace LE.Domain.Features.AcademicRegistry.Offerings.Entities;

/// <summary>A course taught in one term to one group. Unique per (course, term, group).</summary>
public class CourseOffering : ArchivableAcademicEntity, IHasDomainEvents
{
    public const int GroupMaxLength = 16;

    private readonly List<IDomainEvent> _domainEvents = [];
    private readonly List<OfferingLecturer> _lecturers = [];

    public Guid CourseId { get; private set; }
    public Guid TermId { get; private set; }
    public string GroupCode { get; private set; } = string.Empty;
    public OfferingStatus Status { get; private set; }
    public IReadOnlyCollection<OfferingLecturer> Lecturers => _lecturers.AsReadOnly();
    public IReadOnlyCollection<IDomainEvent> DomainEvents => _domainEvents.AsReadOnly();

    protected CourseOffering()
    {
    }

    [SetsRequiredMembers]
    private CourseOffering(Guid courseId, Guid termId, string groupCode)
    {
        CourseId = courseId;
        TermId = termId;
        GroupCode = groupCode;
        Status = OfferingStatus.Draft;
        CreatedBy = ICurrentActorProvider.SystemActor;
    }

    public static CourseOffering Create(Guid courseId, Guid termId, string? groupCode)
    {
        AcademicReference.RequireId(courseId, "Choose a course.");
        AcademicReference.RequireId(termId, "Choose a term.");
        var group = AcademicCode.Normalize(groupCode);
        group = group.Length == 0 ? "A" : AcademicCode.Require(group, "Group", GroupMaxLength);
        return new CourseOffering(courseId, termId, group);
    }

    public void AssignLecturer(string userId, LecturerRole role, DateTimeOffset now)
    {
        EnsureNotClosed();
        var reference = AcademicReference.RequireUserId(userId);

        if (!Enum.IsDefined(role))
        {
            throw new AcademicRuleException("Choose a supported lecturer role.");
        }

        var existing = _lecturers.FirstOrDefault(item => string.Equals(item.UserId, reference, StringComparison.Ordinal));

        if (existing is not null)
        {
            if (existing.Role == role)
            {
                return;
            }

            if (existing.Role == LecturerRole.Lead && Status == OfferingStatus.Active && LeadCount() == 1)
            {
                throw new AcademicRuleException("An active offering needs at least one lead lecturer.");
            }

            existing.ChangeRole(role);
        }
        else
        {
            _lecturers.Add(new OfferingLecturer(Id, reference, role));
        }

        RaiseDomainEvent(new LecturerAssignedEvent(Id, reference, role, now));
    }

    public OfferingLecturer UnassignLecturer(string userId)
    {
        EnsureNotClosed();
        var existing = _lecturers.FirstOrDefault(item => string.Equals(item.UserId, userId?.Trim(), StringComparison.Ordinal))
            ?? throw new AcademicRuleException("This lecturer is not assigned to the offering.");

        if (existing.Role == LecturerRole.Lead && Status == OfferingStatus.Active && LeadCount() == 1)
        {
            throw new AcademicRuleException("An active offering needs at least one lead lecturer.");
        }

        _lecturers.Remove(existing);
        return existing;
    }

    public void Activate()
    {
        if (Status != OfferingStatus.Draft)
        {
            throw new AcademicRuleException("Only a draft offering can be activated.");
        }

        if (LeadCount() == 0)
        {
            throw new AcademicRuleException("Assign a lead lecturer before activating the offering.");
        }

        Status = OfferingStatus.Active;
    }

    public void Close()
    {
        if (Status == OfferingStatus.Closed)
        {
            throw new AcademicRuleException("This offering is already closed.");
        }

        Status = OfferingStatus.Closed;
    }

    public void EnsureNotClosed()
    {
        if (Status == OfferingStatus.Closed)
        {
            throw new AcademicRuleException("This offering is closed and can no longer be changed.");
        }
    }

    public void RaiseDomainEvent(IDomainEvent domainEvent)
    {
        _domainEvents.Add(domainEvent);
    }

    public void ClearDomainEvents()
    {
        _domainEvents.Clear();
    }

    private int LeadCount()
    {
        return _lecturers.Count(item => item.Role == LecturerRole.Lead);
    }
}
