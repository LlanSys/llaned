namespace LE.SharedKernel.Features.ControlPlane.Billing;

/// <summary>The values that billing requests and screens may use. They match the names of the domain's enums.</summary>
public static class BillingChoices
{
    public const string Month = "Month";
    public const string Term = "Term";
    public const string Year = "Year";
    public const string PerScript = "PerScript";
    public const string CostPlus = "CostPlus";
    public const string Shared = "Shared";
    public const string ProviderBill = "ProviderBill";

    public const string Invoice = "Invoice";
    public const string CreditNote = "CreditNote";
    public const string Draft = "Draft";
    public const string Approved = "Approved";
    public const string Discarded = "Discarded";
    public const string Issued = "Issued";
    public const string Credited = "Credited";
    public const string PartlyPaid = "PartlyPaid";
    public const string Paid = "Paid";

    public const string BankTransfer = "BankTransfer";
    public const string MobileMoney = "MobileMoney";
    public const string Cheque = "Cheque";
    public const string TaxWithheld = "TaxWithheld";

    public static IReadOnlyList<string> InvoiceStates { get; } = [Draft, Approved, Issued, PartlyPaid, Paid, Credited, Discarded];

    public static IReadOnlyList<string> PaymentMethods { get; } = [BankTransfer, MobileMoney, Cheque, TaxWithheld];

    public static IReadOnlyList<string> Currencies { get; } = ["KES", "USD"];

    public static IReadOnlyList<string> PeriodKinds { get; } = [Month, Term, Year];

    public static IReadOnlyList<string> PricingModels { get; } = [PerScript, CostPlus];

    public static IReadOnlyList<string> MonthlyCostKinds { get; } = [Shared, ProviderBill];

    public static IReadOnlyList<string> PaidUnits { get; } = ["token", "page"];
}
