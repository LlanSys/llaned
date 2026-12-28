namespace LE.Domain.Features.ControlPlane.Billing.Enums;

/// <summary>Shared: hosting, storage, email and licences, divided by scripts graded. ProviderBill: what a provider really charged.</summary>
public enum MonthlyCostKind
{
    Shared = 1,
    ProviderBill = 2
}
