using Microsoft.EntityFrameworkCore;
using LE.Domain.Features.IAM.Permissions.Contracts.Repositories;
using LE.Domain.Features.IAM.Permissions.Entities;
using LE.Persistence.Common.Repositories;
using LE.Persistence.Features.IAM.DataContext;

namespace LE.Persistence.Features.IAM.Permissions.Repositories;

public sealed class IamPermissionRepository(IamDBContext context)
    : Repository<Permission>(context), IPermissionRepository
{
    public Task<bool> HasUsedKeyAsync(string key, CancellationToken cancellationToken)
    {
        var tenantId = context.CurrentTenantId;
        return context.Permissions.IgnoreQueryFilters().AnyAsync(permission =>
            permission.TenantId == tenantId && permission.Key == key, cancellationToken);
    }
}
