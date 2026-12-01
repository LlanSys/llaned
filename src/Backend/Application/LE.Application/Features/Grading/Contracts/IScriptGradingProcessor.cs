namespace LE.Application.Features.Grading.Contracts;

/// <summary>Leases due script grades and grades them. Returns the number of grades it advanced.</summary>
public interface IScriptGradingProcessor
{
    Task<int> ProcessDueAsync(CancellationToken cancellationToken);

    Task<int> ProcessTenantAsync(Guid tenantId, CancellationToken cancellationToken);
}
