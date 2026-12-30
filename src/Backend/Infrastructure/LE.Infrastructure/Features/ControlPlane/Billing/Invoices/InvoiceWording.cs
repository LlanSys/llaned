using System.Globalization;
using LE.Domain.Features.ControlPlane.Billing;
using LE.Domain.Features.ControlPlane.Billing.Enums;
using LE.Domain.Features.ControlPlane.Billing.Pricing;
using LE.SharedKernel.Features.ControlPlane.Billing.Dtos;

namespace LE.Infrastructure.Features.ControlPlane.Billing.Invoices;

/// <summary>The words a client reads on its invoice. They never name a cost, markup or margin.</summary>
internal static class InvoiceWording
{
    public static InvoiceLineResponse Describe(InvoiceLine line, PricedPeriod priced)
    {
        var percent = line.Quantity.ToString("0.####", CultureInfo.InvariantCulture);
        var included = priced.Version!.IncludedScripts.ToString("N0", CultureInfo.InvariantCulture);

        return line.Kind switch
        {
            InvoiceLineKind.BaseFee => new InvoiceLineResponse(line.Kind.ToString(), priced.ActiveDays == priced.Period.Range.Days
                ? "Base fee" : $"Base fee, {priced.ActiveDays} of {priced.Period.Range.Days} days", null, null, line.Amount),
            InvoiceLineKind.ExtraScripts => new InvoiceLineResponse(line.Kind.ToString(), $"Scripts graded above the {included} included", line.Quantity, line.UnitPrice, line.Amount),
            InvoiceLineKind.Usage => new InvoiceLineResponse(line.Kind.ToString(), "Grading usage", null, null, line.Amount),
            InvoiceLineKind.MinimumCharge => new InvoiceLineResponse(line.Kind.ToString(), "Added to reach the minimum charge", null, null, line.Amount),
            InvoiceLineKind.Discount => new InvoiceLineResponse(line.Kind.ToString(), $"Discount, {percent}%", null, null, line.Amount),
            InvoiceLineKind.Tax => new InvoiceLineResponse(line.Kind.ToString(), $"{priced.TaxName}, {percent}%", null, null, line.Amount),
            _ => throw new ArgumentOutOfRangeException(nameof(line), line.Kind, "Unsupported invoice line.")
        };
    }

    public static string Period(BillingRange period)
    {
        return $"{BillingBook.Day(period.Start)} to {BillingBook.Day(period.End)}";
    }

    public static string Money(decimal amount)
    {
        return amount.ToString("N2", CultureInfo.InvariantCulture);
    }
}
