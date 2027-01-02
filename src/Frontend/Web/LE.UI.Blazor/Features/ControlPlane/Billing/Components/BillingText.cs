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

    public static string PaymentMethod(string value)
    {
        return value switch
        {
            BillingChoices.BankTransfer => "Bank Transfer",
            BillingChoices.MobileMoney => "M-Pesa",
            BillingChoices.TaxWithheld => "Tax Withheld",
            _ => value
        };
    }

    public static string InvoiceState(string value)
    {
        return string.Equals(value, BillingChoices.PartlyPaid, StringComparison.Ordinal) ? "Partly Paid" : value;
    }

    public static string EmailState(string value)
    {
        return string.Equals(value, "Pending", StringComparison.Ordinal) ? "Waiting" : value;
    }

    public static Color StateColor(string state)
    {
        return state switch
        {
            "Open" or "Settled" or "Issued" or "Sent" or "Paid" => Color.Success,
            "Closing" or "Unknown" or "Draft" or "Pending" => Color.Warning,
            "Approved" or "PartlyPaid" => Color.Info,
            "Failed" => Color.Error,
            _ => Color.Default
        };
    }
}
