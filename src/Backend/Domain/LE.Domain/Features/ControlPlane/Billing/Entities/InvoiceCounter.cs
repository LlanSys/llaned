using System.Globalization;

namespace LE.Domain.Features.ControlPlane.Billing.Entities;

/// <summary>
/// The last number used in a series. It moves in the same transaction that saves the invoice, so a failure gives the number
/// back and no gap is left.
/// </summary>
public sealed class InvoiceCounter
{
    public const string Invoices = "invoice";
    public const string CreditNotes = "credit-note";

    public required string Series
    {
        get; init;
    }

    public int Last
    {
        get; private set;
    }

    public string Next(string prefix)
    {
        Last++;
        return prefix + Last.ToString("D6", CultureInfo.InvariantCulture);
    }
}
