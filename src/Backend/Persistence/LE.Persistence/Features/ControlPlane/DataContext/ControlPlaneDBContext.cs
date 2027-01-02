using LE.Domain.Features.ControlPlane.Billing.Entities;
using LE.Domain.Features.ControlPlane.Kyc.Entities;
using LE.Domain.Features.ControlPlane.WorkTasks.Entities;
using LE.Domain.Features.ControlPlane.Auditing.Entities;
using LE.Domain.Features.ControlPlane.Tenants.Entities;
using LE.Domain.Shared.Contracts.Common;
using LE.Persistence.Common;
using LE.Persistence.Logging;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using LE.Domain.Features.ControlPlane.Modules.Entities;
using LE.Domain.Features.ControlPlane.Support.Entities;

namespace LE.Persistence.Features.ControlPlane.DataContext;

public class ControlPlaneDBContext : DbContext
{
    private readonly ICurrentActorProvider? _actorProvider;
    private readonly ILogger<ControlPlaneDBContext>? _logger;
    internal TimeProvider Clock
    {
        get;
    }

    public ControlPlaneDBContext(
        DbContextOptions<ControlPlaneDBContext> options,
        TimeProvider timeProvider,
        ICurrentActorProvider actorProvider,
        ILogger<ControlPlaneDBContext>? logger = null
    ) : base(options)
    {
        _actorProvider = actorProvider;
        _logger = logger;
        Clock = timeProvider;
    }

    protected ControlPlaneDBContext(
        DbContextOptions options,
        TimeProvider timeProvider,
        ICurrentActorProvider actorProvider,
        ILogger<ControlPlaneDBContext>? logger = null
    ) : base(options)
    {
        _actorProvider = actorProvider;
        _logger = logger;
        Clock = timeProvider;
    }

    public DbSet<BillingAccount> BillingAccounts
    {
        get; set;
    }
    public DbSet<BillingAccountWorkspace> BillingAccountWorkspaces
    {
        get; set;
    }
    public DbSet<PricePlan> PricePlans
    {
        get; set;
    }
    public DbSet<PricePlanVersion> PricePlanVersions
    {
        get; set;
    }
    public DbSet<AccountPlan> AccountPlans
    {
        get; set;
    }
    public DbSet<BillingPeriod> BillingPeriods
    {
        get; set;
    }
    public DbSet<ExchangeRate> ExchangeRates
    {
        get; set;
    }
    public DbSet<TaxRate> TaxRates
    {
        get; set;
    }
    public DbSet<MonthlyCost> MonthlyCosts
    {
        get; set;
    }
    public DbSet<Invoice> Invoices
    {
        get; set;
    }
    public DbSet<InvoiceFile> InvoiceFiles
    {
        get; set;
    }
    public DbSet<InvoiceCounter> InvoiceCounters
    {
        get; set;
    }
    public DbSet<InvoiceDelivery> InvoiceDeliveries
    {
        get; set;
    }
    public DbSet<BillingPayment> BillingPayments
    {
        get; set;
    }
    public DbSet<PaymentAllocation> PaymentAllocations
    {
        get; set;
    }
    public DbSet<BillingStatement> BillingStatements
    {
        get; set;
    }
    public DbSet<BillingChange> BillingChanges
    {
        get; set;
    }
    public DbSet<ProviderPrice> ProviderPrices
    {
        get; set;
    }
    public DbSet<UsageCostEntry> UsageCostEntries
    {
        get; set;
    }
    public DbSet<BillableUnitEntry> BillableUnitEntries
    {
        get; set;
    }
    public DbSet<UsageLedgerStart> UsageLedgerStart
    {
        get; set;
    }
    public DbSet<OperationalTaskAssignment> TaskAssignments
    {
        get; set;
    }
    public DbSet<OperationalTaskAssignmentEvent> TaskAssignmentEvents
    {
        get; set;
    }
    public DbSet<KycRetentionPolicy> KycRetentionPolicies
    {
        get; set;
    }
    public DbSet<KycRetentionPolicySelection> KycRetentionPolicySelection
    {
        get; set;
    }
    public DbSet<KycRetentionCase> KycRetentionCases
    {
        get; set;
    }
    public DbSet<KycRetentionAudit> KycRetentionAudit
    {
        get; set;
    }
    public DbSet<KycUploadReservation> KycUploadReservations
    {
        get; set;
    }
    public DbSet<KycDocument> KycDocuments
    {
        get; set;
    }
    public DbSet<KycDocumentReview> KycDocumentReviews
    {
        get; set;
    }
    public DbSet<KycSubmissionLink> KycSubmissionLinks
    {
        get; set;
    }
    public DbSet<ModuleDefinition> ModuleDefinitions
    {
        get; set;
    }
    public DbSet<ModuleCatalogueEntry> ModuleCatalogue
    {
        get; set;
    }
    public DbSet<ModuleFeatureFlag> ModuleFeatureFlags
    {
        get; set;
    }
    public DbSet<SupportGrant> SupportGrants
    {
        get; set;
    }
    public DbSet<SupportAudit> SupportAudit
    {
        get; set;
    }
    public DbSet<Tenant> Tenants
    {
        get; set;
    }
    public DbSet<TenantAdministratorInvitation> AdministratorInvitations
    {
        get; set;
    }
    public DbSet<TenantModule> TenantModules
    {
        get; set;
    }
    public DbSet<DeploymentStamp> DeploymentStamps
    {
        get; set;
    }
    public DbSet<ImpersonationRecord> ImpersonationRecords
    {
        get; set;
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        ArgumentNullException.ThrowIfNull(modelBuilder);
        base.OnModelCreating(modelBuilder);

        modelBuilder.HasSequence<long>("CustomerNumbers").StartsAt(1).IncrementsBy(1);

        modelBuilder.ApplyConfigurationsFromAssembly(
            typeof(ControlPlaneDBContext).Assembly,
            type => type.Namespace?.StartsWith("LE.Persistence.Features.ControlPlane", StringComparison.Ordinal) == true &&
                    !(type.Namespace?.Contains("PostgreSql") == true) &&
                    true);

        if (Database.IsNpgsql())
        {
            DBContextHelper.ConfigurePostgreSqlConcurrency(modelBuilder);
        }
    }

    public override async Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            // Note: Control Plane is not tenant-filtered. TenantId is Guid.Empty.
            DBContextHelper.StampPostgreSqlConcurrency(this);
            DBContextHelper.UpdateAuditAndSoftDelete(ChangeTracker, _actorProvider?.ActorId ?? ICurrentActorProvider.SystemActor, Guid.Empty, Clock.GetUtcNow());
            return await base.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        }
        catch (DbUpdateConcurrencyException ex)
        {
            foreach (var entry in ex.Entries)
            {
                var key = entry.Metadata.FindPrimaryKey();
                var entityId = key is null
                    ? "(unknown)"
                    : string.Join(",", key.Properties.Select(property =>
                        entry.Property(property.Name).CurrentValue?.ToString() ?? "(null)"));

                if (_logger is not null)
                {
                    PersistenceLogDefinitions.LogConcurrencyConflict(_logger, entry.Entity.GetType().Name, entityId);
                }

                _ = await entry.GetDatabaseValuesAsync(cancellationToken).ConfigureAwait(false);
            }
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

            throw;
        }
        catch (Exception ex)
        {
            if (_logger is not null)
            {
                PersistenceLogDefinitions.LogDBContextSaveChangesError(_logger, nameof(ControlPlaneDBContext), ex);
            }

            throw;
        }
    }
}
