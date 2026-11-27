using LE.Domain.Features.AcademicRegistry.Contracts;
using LE.Domain.Features.AcademicRegistry.Courses.Entities;
using LE.Domain.Features.AcademicRegistry.Departments.Entities;
using LE.Domain.Features.AcademicRegistry.Faculties.Entities;
using LE.Domain.Features.AcademicRegistry.Offerings.Contracts.Repositories;
using LE.Domain.Features.AcademicRegistry.Programmes.Entities;
using LE.Domain.Features.AcademicRegistry.Students.Contracts.Repositories;
using LE.Domain.Features.AcademicRegistry.Students.Entities;
using LE.Domain.Features.AcademicRegistry.Terms.Entities;
using LE.Domain.Shared.Contracts.Repositories;
using LE.Persistence.Common;
using LE.Persistence.Common.Repositories;
using LE.Persistence.Features.AcademicRegistry.DataContext;
using LE.Persistence.Logging;
using MediatR;
using Microsoft.Extensions.Logging;

namespace LE.Persistence.Features.AcademicRegistry;

public sealed class AcademicRegistryUnitOfWork(
    AcademicRegistryDBContext context,
    ICourseOfferingRepository offerings,
    IRosterRepository rosters,
    IPublisher publisher,
    ILogger<AcademicRegistryUnitOfWork> logger)
    : BaseUnitOfWork<AcademicRegistryDBContext>(context, publisher, logger, context.Clock), IAcademicRegistryUnitOfWork
{
    public IRepository<Faculty> Faculties { get; } = new Repository<Faculty>(context);
    public IRepository<Department> Departments { get; } = new Repository<Department>(context);
    public IRepository<Programme> Programmes { get; } = new Repository<Programme>(context);
    public IRepository<Course> Courses { get; } = new Repository<Course>(context);
    public IRepository<AcademicTerm> Terms { get; } = new Repository<AcademicTerm>(context);
    public ICourseOfferingRepository Offerings { get; } = offerings;
    public IRepository<Student> Students { get; } = new Repository<Student>(context);
    public IRepository<Enrollment> Enrollments { get; } = new Repository<Enrollment>(context);
    public IRosterRepository Rosters { get; } = rosters;

    private readonly IPublisher _publisher = publisher;
    private readonly ILogger<AcademicRegistryUnitOfWork> _logger = logger;

    public async Task PublishCommittedEventsAsync(CancellationToken cancellationToken)
    {
        var events = Context.GetCollectedDomainEvents().ToArray();
        Context.ClearCollectedDomainEvents();

        foreach (var domainEvent in events)
        {
            await _publisher.Publish(domainEvent, cancellationToken).ConfigureAwait(false);
        }

        PersistenceLogDefinitions.LogEventsPublished(_logger, events.Length);
    }
}
