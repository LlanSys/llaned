using LE.Domain.Shared;
using LE.Domain.Features.ControlPlane.Contracts;
using LE.Domain.Features.ControlPlane.Tenants.Enums;
using LE.Domain.Shared.Contracts.Common;
using LE.Infrastructure.Configuration;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace LE.Infrastructure.Contracts.Implementations.Common;

/// <summary>
/// Platform directory for background workers: active workspaces on this deployment stamp that hold an active
/// module entitlement. Workers then open a tenant scope per workspace.
/// </summary>
internal sealed class ModuleTenantDirectory(IControlPlaneUnitOfWork unit, IOptions<OrgSettings> options) : IModuleTenantDirectory
{
    public async Task<IReadOnlyList<Guid>> GetActiveTenantsAsync(string moduleKey, CancellationToken cancellationToken)
    {
        // Tenant module keys are stored normalized, so plain equality matches on every provider and uses the index.
        var key = ModuleKeys.Normalize(moduleKey);
        var stamp = options.Value.DeploymentStampId;
        return await unit.Tenants.FindAll()
            .Where(tenant => tenant.Status == TenantStatus.Active
                && (stamp == null || tenant.DeploymentStampId == stamp)
                && tenant.Modules.Any(module => module.IsActive && module.ModuleKey == key))
            .OrderBy(tenant => tenant.Id)
            .Select(tenant => tenant.Id)
            .Take(10_000)
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);
    }
}
