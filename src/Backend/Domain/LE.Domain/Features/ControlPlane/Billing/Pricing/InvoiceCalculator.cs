using LE.Domain.Features.ControlPlane.Billing.Enums;

namespace LE.Domain.Features.ControlPlane.Billing.Pricing;

/// <summary>
/// Turns a plan and a period's usage into invoice lines. It reads nothing else, so the same input always gives the same
/// lines. Every line is rounded, and the totals are sums of the rounded lines.
/// </summary>
public static class InvoiceCalculator
{
    public static InvoiceCalculation Calculate(InvoiceInput input)
    {
        ArgumentNullException.ThrowIfNull(input);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(input.PeriodDays);
        ArgumentOutOfRangeException.ThrowIfNegative(input.ActiveDays);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(input.ActiveDays, input.PeriodDays);

        var terms = input.Terms;
        var lines = new List<InvoiceLine>
        {
            Line(InvoiceLineKind.BaseFee, 1, terms.BaseFee, terms.BaseFee * input.ActiveDays / input.PeriodDays)
        };

        switch (terms.Model)
        {
            case PricingModel.PerScript:
                var extra = Math.Max(0, input.Scripts - terms.IncludedScripts);
                lines.Add(Line(InvoiceLineKind.ExtraScripts, extra, terms.ExtraScriptPrice, extra * terms.ExtraScriptPrice));
                break;
            case PricingModel.CostPlus when input.UsageCost is { } cost:
                var charge = cost * (1 + ((terms.MarkupPercent ?? 0m) / 100m));
                lines.Add(Line(InvoiceLineKind.Usage, 1, BillingCurrencies.Round(charge), charge));
                break;
            case PricingModel.CostPlus:
                break;
            default:
                throw new ArgumentOutOfRangeException(nameof(input), terms.Model, "Unsupported pricing model.");
        }

        var subtotal = lines.Sum(line => line.Amount);

        if (terms.MinimumCharge is { } minimum && subtotal < minimum)
        {
            lines.Add(Line(InvoiceLineKind.MinimumCharge, 1, minimum - subtotal, minimum - subtotal));
        }

        if (input.DiscountPercent > 0)
        {
            var before = lines.Sum(line => line.Amount);
            lines.Add(Line(InvoiceLineKind.Discount, input.DiscountPercent, 0m, -before * input.DiscountPercent / 100m));
        }

        lines.AddRange((input.Adjustments ?? []).Select(amount => Line(InvoiceLineKind.Adjustment, 1, amount, amount)));

        if (input.TaxPercent is { } tax)
        {
            var net = lines.Sum(line => line.Amount);
            lines.Add(Line(InvoiceLineKind.Tax, tax, 0m, net * tax / 100m));
        }

        return new InvoiceCalculation(lines);
    }

    /// <summary>The share of a price that is left after cost: a 50% markup on 100 is a 33.3% margin. Null without a price.</summary>
    public static decimal? MarginPercent(decimal price, decimal cost)
    {
        return price > 0 ? (price - cost) / price * 100m : null;
    }

    private static InvoiceLine Line(InvoiceLineKind kind, decimal quantity, decimal unitPrice, decimal amount)
    {
        return new InvoiceLine(kind, quantity, unitPrice, BillingCurrencies.Round(amount));
    }
}
