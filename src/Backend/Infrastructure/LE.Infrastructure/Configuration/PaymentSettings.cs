namespace LE.Infrastructure.Configuration;

public sealed class PaymentSettings
{
    public const string SectionName = "Payments";

    /// <summary>
    /// Off by default. When off, the payments API and its public provider callbacks do not exist, pending payments are
    /// not reconciled, and no workspace can use the Payments module. Stored payments are kept.
    /// </summary>
    public bool Enabled
    {
        get; set;
    }

    public string Provider { get; set; } = "NoOp";
    public bool AllowNoOpInProduction
    {
        get; set;
    }
    public StripePaymentSettings Stripe { get; set; } = new();
    public MpesaPaymentSettings Mpesa { get; set; } = new();
}
