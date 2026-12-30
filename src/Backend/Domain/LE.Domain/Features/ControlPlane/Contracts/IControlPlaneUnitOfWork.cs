using LE.Domain.Features.ControlPlane.Billing.Entities;
using LE.Domain.Features.ControlPlane.Kyc.Entities;
using LE.Domain.Features.ControlPlane.WorkTasks.Entities;
using LE.Domain.Features.ControlPlane.Auditing.Contracts.Repositories;
using LE.Domain.Features.ControlPlane.Tenants.Contracts.Repositories;
using System;
using LE.Domain.Features.ControlPlane.Tenants.Entities;
using LE.Domain.Shared.Contracts.Repositories;
using System.Threading;
using System.Threading.Tasks;
using LE.Domain.Features.ControlPlane.Modules.Entities;
using LE.Domain.Features.ControlPlane.Support.Entities;

namespace LE.Domain.Features.ControlPlane.Contracts;

public interface IControlPlaneUnitOfWork : IDisposable, IAsyncDisposable
{
    IRepository<BillingAccount> BillingAccounts
    {
        get;
    }
    IRepository<BillingAccountWorkspace> BillingAccountWorkspaces
    {
        get;
    }
    IRepository<PricePlan> PricePlans
    {
        get;
    }
    IRepository<PricePlanVersion> PricePlanVersions
    {
        get;
    }
    IRepository<AccountPlan> AccountPlans
    {
        get;
    }
    IRepository<BillingPeriod> BillingPeriods
    {
        get;
    }
    IRepository<ExchangeRate> ExchangeRates
    {
        get;
    }
    IRepository<TaxRate> TaxRates
    {
        get;
    }
    IRepository<MonthlyCost> MonthlyCosts
    {
        get;
    }
    IRepository<Invoice> Invoices
    {
        get;
    }
    IRepository<InvoiceFile> InvoiceFiles
    {
        get;
    }
    IRepository<InvoiceCounter> InvoiceCounters
    {
        get;
    }
    IRepository<InvoiceDelivery> InvoiceDeliveries
    {
        get;
    }
    IRepository<BillingPayment> BillingPayments
    {
        get;
    }
    IRepository<PaymentAllocation> PaymentAllocations
    {
        get;
    }
    IRepository<BillingStatement> BillingStatements
    {
        get;
    }
    IRepository<BillingChange> BillingChanges
    {
        get;
    }
    IRepository<ProviderPrice> ProviderPrices
    {
        get;
    }
    IRepository<UsageCostEntry> UsageCostEntries
    {
        get;
    }
    IRepository<BillableUnitEntry> BillableUnitEntries
    {
        get;
    }
    IRepository<UsageLedgerStart> UsageLedgerStart
    {
        get;
    }
    IRepository<OperationalTaskAssignment> TaskAssignments
    {
        get;
    }
    IRepository<OperationalTaskAssignmentEvent> TaskAssignmentEvents
    {
        get;
    }
    IRepository<KycRetentionPolicy> KycRetentionPolicies
    {
        get;
    }
    IRepository<KycRetentionPolicySelection> KycRetentionPolicySelection
    {
        get;
    }
    IRepository<KycRetentionCase> KycRetentionCases
    {
        get;
    }
    IRepository<KycRetentionAudit> KycRetentionAudit
    {
        get;
    }
    IRepository<KycUploadReservation> KycUploadReservations
    {
        get;
    }
    IRepository<KycDocument> KycDocuments
    {
        get;
    }
    IRepository<KycDocumentReview> KycDocumentReviews
    {
        get;
    }
    IRepository<KycSubmissionLink> KycSubmissionLinks
    {
        get;
    }
    IRepository<SupportGrant> SupportGrants
    {
        get;
    }
    IRepository<SupportAudit> SupportAudit
    {
        get;
    }
    IRepository<ModuleCatalogueEntry> Catalogue
    {
        get;
    }
    IRepository<ModuleFeatureFlag> FeatureFlags
    {
        get;
    }
    IRepository<ModuleDefinition> Modules
    {
        get;
    }
    IRepository<TenantModule> TenantModules
    {
        get;
    }
    IRepository<TenantAdministratorInvitation> AdministratorInvitations
    {
        get;
    }
    ITenantRepository Tenants
    {
        get;
    }
    IDeploymentStampRepository DeploymentStamps
    {
        get;
    }
    IImpersonationRecordRepository ImpersonationRecords
    {
        get;
    }

    Task<int> CompleteAsync(CancellationToken cancellationToken = default);
}
