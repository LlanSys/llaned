namespace LE.Application.Features.Intake.Contracts;

/// <summary>Leases due scripts and runs them through scan, match and extract. Returns the number of scripts it advanced.</summary>
public interface IIntakeScriptProcessor
{
    Task<int> ProcessDueAsync(CancellationToken cancellationToken);

    Task<int> ProcessTenantAsync(Guid tenantId, CancellationToken cancellationToken);
}
