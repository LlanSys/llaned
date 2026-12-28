using LE.SharedKernel.Features.ControlPlane.Billing;
using MudBlazor;

namespace LE.UI.Blazor.Features.ControlPlane.Billing.Components;

/// <summary>Words for the values that the billing API sends as keys.</summary>
internal static class BillingText
{
    public static string PeriodKind(string value)
    {
        return value switch
        {
            BillingChoices.Month => "Monthly",
            BillingChoices.Term => "Termly",
            BillingChoices.Year => "Yearly",
            _ => value
        };
    }

    public static string Model(string value)
    {
        return value switch
        {
            BillingChoices.PerScript => "Fee And Price Per Script",
            BillingChoices.CostPlus => "Fee And Cost Plus Markup",
            _ => value
        };
    }

    public static string CostKind(string value)
    {
        return string.Equals(value, BillingChoices.ProviderBill, StringComparison.Ordinal) ? "Provider Bill" : "Shared Cost";
    }

    public static Color StateColor(string state)
    {
        return state switch
        {
            "Open" or "Settled" => Color.Success,
            "Closing" or "Unknown" => Color.Warning,
            _ => Color.Default
        };
    }
}
