using LE.Domain.Features.IAM.Permissions.Entities;
using LE.Domain.Shared.Contracts.Repositories;

namespace LE.Domain.Features.IAM.Permissions.Contracts.Repositories;

public interface IPermissionRepository : IRepository<Permission>
{
    Task<bool> HasUsedKeyAsync(string key, CancellationToken cancellationToken);
}
