using LE.Domain.Features.AcademicRegistry.Offerings.Entities;
using LE.Domain.Shared.Contracts.Repositories;

namespace LE.Domain.Features.AcademicRegistry.Offerings.Contracts.Repositories;

public interface ICourseOfferingRepository : IRepository<CourseOffering>
{
    /// <summary>Loads a tracked offering with its lecturers for a change.</summary>
    Task<CourseOffering?> FindWithLecturersAsync(Guid offeringId, CancellationToken cancellationToken);

    /// <summary>Serialises roster changes to one offering inside the current transaction.</summary>
    Task LockAsync(Guid offeringId, CancellationToken cancellationToken);
}
