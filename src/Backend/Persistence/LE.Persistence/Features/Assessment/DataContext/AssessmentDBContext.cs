using LE.Domain.Features.Assessment.Exams.Entities;
using LE.Domain.Features.Assessment.Moderation.Entities;
using LE.Domain.Features.Assessment.Questions.Entities;
using LE.Domain.Features.Assessment.Schemes.Entities;
using LE.Domain.Features.Assessment.Sections.Entities;
using LE.Domain.Shared.Contracts.Common;
using LE.Domain.Shared.Entities;
using LE.Persistence.Common;
using LE.Persistence.Logging;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace LE.Persistence.Features.Assessment.DataContext;

public class AssessmentDBContext : DbContext, ITenantFilteredDBContext, IDomainEventBuffer
{
    private readonly ICurrentTenantProvider? _tenantProvider;
    private readonly ICurrentActorProvider? _actorProvider;
    private readonly ILogger<AssessmentDBContext>? _logger;
    private readonly List<IDomainEvent> _collectedDomainEvents = [];

    public AssessmentDBContext(
        DbContextOptions<AssessmentDBContext> options,
        TimeProvider timeProvider,
        ICurrentTenantProvider tenantProvider,
        ICurrentActorProvider actorProvider,
        ILogger<AssessmentDBContext>? logger = null)
        : base(options)
    {
        _tenantProvider = tenantProvider;
        _actorProvider = actorProvider;
        _logger = logger;
        Clock = timeProvider;
    }

    protected AssessmentDBContext(
        DbContextOptions options,
        TimeProvider timeProvider,
        ICurrentTenantProvider tenantProvider,
        ICurrentActorProvider actorProvider,
        ILogger<AssessmentDBContext>? logger = null)
        : base(options)
    {
        _tenantProvider = tenantProvider;
        _actorProvider = actorProvider;
        _logger = logger;
        Clock = timeProvider;
    }

    internal TimeProvider Clock { get; }

    public DbSet<Exam> Exams { get; set; }
    public DbSet<ExamSection> ExamSections { get; set; }
    public DbSet<Question> Questions { get; set; }
    public DbSet<QuestionPart> QuestionParts { get; set; }
    public DbSet<QuestionOption> QuestionOptions { get; set; }
    public DbSet<MarkingScheme> MarkingSchemes { get; set; }
    public DbSet<SchemeAnswer> SchemeAnswers { get; set; }
    public DbSet<RubricCriterion> RubricCriteria { get; set; }
    public DbSet<ModerationEvent> ModerationEvents { get; set; }

    public Guid CurrentTenantId => _tenantProvider?.TenantId ?? Guid.Empty;

    public IReadOnlyList<IDomainEvent> GetCollectedDomainEvents()
    {
        return _collectedDomainEvents.AsReadOnly();
    }

    public void ClearCollectedDomainEvents()
    {
        _collectedDomainEvents.Clear();
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        ArgumentNullException.ThrowIfNull(modelBuilder);
        base.OnModelCreating(modelBuilder);

        modelBuilder.ApplyConfigurationsFromAssembly(
            typeof(AssessmentDBContext).Assembly,
            type => type.Namespace?.StartsWith("LE.Persistence.Features.Assessment", StringComparison.Ordinal) == true
                && type.Namespace?.Contains("PostgreSql", StringComparison.Ordinal) != true);

        DBContextHelper.ApplyStandardModelConventions(modelBuilder, this);
    }

    public override int SaveChanges(bool acceptAllChangesOnSuccess)
    {
        if (_tenantProvider is not null)
        {
            throw new NotSupportedException("Use asynchronous persistence for a tenant-scoped workspace.");
        }

        return base.SaveChanges(acceptAllChangesOnSuccess);
    }

    public override async Task<int> SaveChangesAsync(bool acceptAllChangesOnSuccess, CancellationToken cancellationToken = default)
    {
        try
        {
            if (_tenantProvider is not null)
            {
                DBContextHelper.EnforceTenantOwnership(ChangeTracker, CurrentTenantId);
            }

            var domainEvents = DBContextHelper.CollectDomainEvents(ChangeTracker);
            DBContextHelper.ClearDomainEventsFromAggregates(ChangeTracker);
            DBContextHelper.StampPostgreSqlConcurrency(this);
            DBContextHelper.UpdateAuditAndSoftDelete(ChangeTracker, _actorProvider?.ActorId ?? ICurrentActorProvider.SystemActor,
                CurrentTenantId, Clock.GetUtcNow());

            var result = await base.SaveChangesAsync(acceptAllChangesOnSuccess, cancellationToken).ConfigureAwait(false);
            _collectedDomainEvents.AddRange(domainEvents);
            return result;
        }
        catch (DbUpdateConcurrencyException ex)
        {
            foreach (var entry in ex.Entries)
            {
                var entityId = entry.Entity is BaseEntity entity ? entity.Id.ToString() : "(unknown)";

                if (_logger is not null)
                {
                    PersistenceLogDefinitions.LogConcurrencyConflict(_logger, entry.Entity.GetType().Name, entityId);
                }
            }

            _collectedDomainEvents.Clear();
            throw;
        }
        catch (DbUpdateException ex)
        {
            foreach (var entry in ex.Entries)
            {
                if (_logger is not null)
                {
                    PersistenceLogDefinitions.LogDatabaseError(_logger, entry.Entity.GetType().Name, ex);
                }
            }

            _collectedDomainEvents.Clear();
            throw;
        }
        catch (Exception ex)
        {
            if (_logger is not null)
            {
                PersistenceLogDefinitions.LogDBContextSaveChangesError(_logger, nameof(AssessmentDBContext), ex);
            }

            _collectedDomainEvents.Clear();
            throw;
        }
    }
}
