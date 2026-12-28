namespace LE.Infrastructure.Configuration;

/// <summary>The seller's details on an invoice (section Billing:Seller). Nothing is issued until the name and address are set.</summary>
public sealed class InvoiceSellerSettings
{
    public string LegalName { get; init; } = string.Empty;

    public string TaxPin { get; init; } = string.Empty;

    public string Email { get; init; } = string.Empty;

    public string[] Address { get; init; } = [];

    /// <summary>How to pay, one line each, such as the bank and account number.</summary>
    public string[] PaymentInstructions { get; init; } = [];

    public bool IsComplete => !string.IsNullOrWhiteSpace(LegalName) && Address.Any(line => !string.IsNullOrWhiteSpace(line));
}
