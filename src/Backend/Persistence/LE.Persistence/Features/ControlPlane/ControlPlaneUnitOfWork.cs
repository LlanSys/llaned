using LE.Domain.Features.ControlPlane.Billing.Entities;
using LE.Domain.Features.ControlPlane.Kyc.Entities;
using LE.Domain.Features.ControlPlane.WorkTasks.Entities;
using LE.Domain.Features.ControlPlane.Auditing.Contracts.Repositories;
using LE.Domain.Features.ControlPlane.Contracts;
using LE.Domain.Features.ControlPlane.Tenants.Contracts.Repositories;
using LE.Persistence.Features.ControlPlane.DataContext;
using System;
using LE.Domain.Features.ControlPlane.Tenants.Entities;
using LE.Domain.Shared.Contracts.Repositories;
using LE.Persistence.Common.Repositories;
using System.Threading;
using System.Threading.Tasks;
using LE.Domain.Features.ControlPlane.Modules.Entities;
using LE.Domain.Features.ControlPlane.Support.Entities;

namespace LE.Persistence.Features.ControlPlane;

public class ControlPlaneUnitOfWork : IControlPlaneUnitOfWork
{
    private readonly ControlPlaneDBContext _context;

    public IRepository<BillingAccount> BillingAccounts => new Repository<BillingAccount>(_context);
    public IRepository<BillingAccountWorkspace> BillingAccountWorkspaces => new Repository<BillingAccountWorkspace>(_context);
    public IRepository<PricePlan> PricePlans => new Repository<PricePlan>(_context);
    public IRepository<PricePlanVersion> PricePlanVersions => new Repository<PricePlanVersion>(_context);
    public IRepository<AccountPlan> AccountPlans => new Repository<AccountPlan>(_context);
    public IRepository<BillingPeriod> BillingPeriods => new Repository<BillingPeriod>(_context);
    public IRepository<ExchangeRate> ExchangeRates => new Repository<ExchangeRate>(_context);
    public IRepository<TaxRate> TaxRates => new Repository<TaxRate>(_context);
    public IRepository<MonthlyCost> MonthlyCosts => new Repository<MonthlyCost>(_context);
    public IRepository<Invoice> Invoices => new Repository<Invoice>(_context);
    public IRepository<InvoiceFile> InvoiceFiles => new Repository<InvoiceFile>(_context);
    public IRepository<InvoiceCounter> InvoiceCounters => new Repository<InvoiceCounter>(_context);
    public IRepository<InvoiceDelivery> InvoiceDeliveries => new Repository<InvoiceDelivery>(_context);
    public IRepository<BillingPayment> BillingPayments => new Repository<BillingPayment>(_context);
    public IRepository<PaymentAllocation> PaymentAllocations => new Repository<PaymentAllocation>(_context);
    public IRepository<BillingStatement> BillingStatements => new Repository<BillingStatement>(_context);
    public IRepository<BillingChange> BillingChanges => new Repository<BillingChange>(_context);
    public IRepository<ProviderPrice> ProviderPrices => new Repository<ProviderPrice>(_context);
    public IRepository<UsageCostEntry> UsageCostEntries => new Repository<UsageCostEntry>(_context);
    public IRepository<BillableUnitEntry> BillableUnitEntries => new Repository<BillableUnitEntry>(_context);
    public IRepository<UsageLedgerStart> UsageLedgerStart => new Repository<UsageLedgerStart>(_context);
    public IRepository<OperationalTaskAssignment> TaskAssignments => new Repository<OperationalTaskAssignment>(_context);
    public IRepository<OperationalTaskAssignmentEvent> TaskAssignmentEvents => new Repository<OperationalTaskAssignmentEvent>(_context);
    public IRepository<KycRetentionPolicy> KycRetentionPolicies => new Repository<KycRetentionPolicy>(_context);
    public IRepository<KycRetentionPolicySelection> KycRetentionPolicySelection => new Repository<KycRetentionPolicySelection>(_context);
    public IRepository<KycRetentionCase> KycRetentionCases => new Repository<KycRetentionCase>(_context);
    public IRepository<KycRetentionAudit> KycRetentionAudit => new Repository<KycRetentionAudit>(_context);
    public IRepository<KycUploadReservation> KycUploadReservations => new Repository<KycUploadReservation>(_context);
    public IRepository<KycDocument> KycDocuments => new Repository<KycDocument>(_context);
    public IRepository<KycDocumentReview> KycDocumentReviews => new Repository<KycDocumentReview>(_context);
    public IRepository<KycSubmissionLink> KycSubmissionLinks => new Repository<KycSubmissionLink>(_context);
    public IRepository<SupportGrant> SupportGrants => new Repository<SupportGrant>(_context);
    public IRepository<SupportAudit> SupportAudit => new Repository<SupportAudit>(_context);
    public IRepository<ModuleDefinition> Modules => new Repository<ModuleDefinition>(_context);
    public IRepository<ModuleCatalogueEntry> Catalogue => new Repository<ModuleCatalogueEntry>(_context);
    public IRepository<ModuleFeatureFlag> FeatureFlags => new Repository<ModuleFeatureFlag>(_context);
    public IRepository<TenantModule> TenantModules => new Repository<TenantModule>(_context);
    public IRepository<TenantAdministratorInvitation> AdministratorInvitations => new Repository<TenantAdministratorInvitation>(_context);
    public ITenantRepository Tenants
    {
        get;
    }
    public IDeploymentStampRepository DeploymentStamps
    {
        get;
    }
    public IImpersonationRecordRepository ImpersonationRecords
    {
        get;
    }

    public ControlPlaneUnitOfWork(
        ControlPlaneDBContext context,
        ITenantRepository tenants,
        IDeploymentStampRepository deploymentStamps,
        IImpersonationRecordRepository impersonationRecords)
    {
        _context = context ?? throw new ArgumentNullException(nameof(context));
        Tenants = tenants ?? throw new ArgumentNullException(nameof(tenants));
        DeploymentStamps = deploymentStamps ?? throw new ArgumentNullException(nameof(deploymentStamps));
        ImpersonationRecords = impersonationRecords ?? throw new ArgumentNullException(nameof(impersonationRecords));
    }

    public async Task<int> CompleteAsync(CancellationToken cancellationToken = default)
    {
        return await _context.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
    }

    public void Dispose()
    {
        _context.Dispose();
        GC.SuppressFinalize(this);
    }

    public async ValueTask DisposeAsync()
    {
        await _context.DisposeAsync().ConfigureAwait(false);
        GC.SuppressFinalize(this);
    }
}
