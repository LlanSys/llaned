using LE.Domain.Features.Review.Batches.Entities;
using LE.Domain.Features.Review.Offline.Entities;
using LE.Domain.Features.Review.Scripts.Entities;
using LE.Domain.Features.Review.SecondMarkings.Entities;
using LE.Domain.Shared.Contracts.Common;
using LE.Domain.Shared.Entities;
using LE.Persistence.Common;
using LE.Persistence.Logging;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace LE.Persistence.Features.Review.DataContext;

public class ReviewDBContext : DbContext, ITenantFilteredDBContext, IDomainEventBuffer
{
    private readonly ICurrentTenantProvider? _tenantProvider;
    private readonly ICurrentActorProvider? _actorProvider;
    private readonly ILogger<ReviewDBContext>? _logger;
    private readonly List<IDomainEvent> _collectedDomainEvents = [];

    public ReviewDBContext(
        DbContextOptions<ReviewDBContext> options,
        TimeProvider timeProvider,
        ICurrentTenantProvider tenantProvider,
        ICurrentActorProvider actorProvider,
        ILogger<ReviewDBContext>? logger = null)
        : base(options)
    {
        _tenantProvider = tenantProvider;
        _actorProvider = actorProvider;
        _logger = logger;
        Clock = timeProvider;
    }

    protected ReviewDBContext(
        DbContextOptions options,
        TimeProvider timeProvider,
        ICurrentTenantProvider tenantProvider,
        ICurrentActorProvider actorProvider,
        ILogger<ReviewDBContext>? logger = null)
        : base(options)
    {
        _tenantProvider = tenantProvider;
        _actorProvider = actorProvider;
        _logger = logger;
        Clock = timeProvider;
    }

    internal TimeProvider Clock
    {
        get;
    }

    public DbSet<BatchReview> BatchReviews
    {
        get; set;
    }
    public DbSet<ModerationSampleItem> ModerationSampleItems
    {
        get; set;
    }
    public DbSet<ReviewContributor> ReviewContributors
    {
        get; set;
    }
    public DbSet<ReviewAction> ReviewActions
    {
        get; set;
    }
    public DbSet<ScriptReview> ScriptReviews
    {
        get; set;
    }
    public DbSet<AnswerReview> AnswerReviews
    {
        get; set;
    }
    public DbSet<SecondMarking> SecondMarkings
    {
        get; set;
    }
    public DbSet<SecondMark> SecondMarks
    {
        get; set;
    }
    public DbSet<OfflineDevice> OfflineDevices
    {
        get; set;
    }
    public DbSet<OfflineCheckout> OfflineCheckouts
    {
        get; set;
    }
    public DbSet<OfflineAuditEntry> OfflineAuditEntries
    {
        get; set;
    }
    public DbSet<OfflineMarkingBlock> OfflineMarkingBlocks
    {
        get; set;
    }
    public DbSet<OfflineSyncReceipt> OfflineSyncReceipts
    {
        get; set;
    }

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
            typeof(ReviewDBContext).Assembly,
            type => type.Namespace?.StartsWith("LE.Persistence.Features.Review", StringComparison.Ordinal) == true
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
                PersistenceLogDefinitions.LogDBContextSaveChangesError(_logger, nameof(ReviewDBContext), ex);
            }

            _collectedDomainEvents.Clear();
            throw;
        }
    }
}
