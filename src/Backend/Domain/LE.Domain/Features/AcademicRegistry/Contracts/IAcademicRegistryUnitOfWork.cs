using LE.Domain.Features.AcademicRegistry.Courses.Entities;
using LE.Domain.Features.AcademicRegistry.Departments.Entities;
using LE.Domain.Features.AcademicRegistry.Faculties.Entities;
using LE.Domain.Features.AcademicRegistry.Offerings.Contracts.Repositories;
using LE.Domain.Features.AcademicRegistry.Programmes.Entities;
using LE.Domain.Features.AcademicRegistry.Students.Contracts.Repositories;
using LE.Domain.Features.AcademicRegistry.Students.Entities;
using LE.Domain.Features.AcademicRegistry.Terms.Entities;
using LE.Domain.Shared.Contracts;
using LE.Domain.Shared.Contracts.Repositories;

namespace LE.Domain.Features.AcademicRegistry.Contracts;

public interface IAcademicRegistryUnitOfWork : ITransactionalUnitOfWork
{
    IRepository<Faculty> Faculties { get; }
    IRepository<Department> Departments { get; }
    IRepository<Programme> Programmes { get; }
    IRepository<Course> Courses { get; }
    IRepository<AcademicTerm> Terms { get; }
    ICourseOfferingRepository Offerings { get; }
    IRepository<Student> Students { get; }
    IRepository<Enrollment> Enrollments { get; }
    IRosterRepository Rosters { get; }

    /// <summary>Publishes domain events collected by committed saves, then clears them.</summary>
    Task PublishCommittedEventsAsync(CancellationToken cancellationToken);
}
