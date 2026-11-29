namespace LE.Domain.Shared.Contracts.Common;

/// <summary>Platform lookup for background workers: active workspaces on this stamp entitled to a module.</summary>
public interface IModuleTenantDirectory
{
    Task<IReadOnlyList<Guid>> GetActiveTenantsAsync(string moduleKey, CancellationToken cancellationToken);
}
