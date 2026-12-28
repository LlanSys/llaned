namespace LE.Domain.Features.ControlPlane.Billing.Enums;

/// <summary>PerScript: a base fee that includes scripts, then a price for each extra one. CostPlus: a base fee plus the recorded cost with a markup.</summary>
public enum PricingModel
{
    PerScript = 1,
    CostPlus = 2
}
