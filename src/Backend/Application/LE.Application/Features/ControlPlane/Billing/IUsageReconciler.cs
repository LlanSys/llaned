namespace LE.Application.Features.ControlPlane.Billing;

/// <summary>Compares the work a workspace did with the usage ledger and adds what is missing. Safe to repeat.</summary>
public interface IUsageReconciler
{
    Task ReconcileAsync(CancellationToken cancellationToken);
}
