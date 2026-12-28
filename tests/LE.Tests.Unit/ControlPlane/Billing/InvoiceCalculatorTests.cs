using LE.Domain.Features.ControlPlane.Billing.Enums;
using LE.Domain.Features.ControlPlane.Billing.Pricing;

namespace LE.Tests.Unit.ControlPlane.Billing;

public sealed class InvoiceCalculatorTests
{
    private static readonly InvoiceTerms PerScript = new(PricingModel.PerScript, 10_000m, 500, 12.5m, null, null);
    private static readonly InvoiceTerms CostPlus = new(PricingModel.CostPlus, 1_000m, 0, 0m, null, 50m);

    [Theory]
    [InlineData(0, 10_000)]
    [InlineData(500, 10_000)]
    [InlineData(501, 10_012.5)]
    [InlineData(700, 12_500)]
    public void ScriptsAreChargedOnlyAboveTheIncludedNumber(int scripts, decimal expected)
    {
        Assert.Equal(expected, InvoiceCalculator.Calculate(Input(PerScript, scripts: scripts)).Total);
    }

    [Fact]
    public void AMinimumThenADiscountThenTaxAreAddedInThatOrder()
    {
        var terms = PerScript with
        {
            MinimumCharge = 20_000m
        };

        var result = InvoiceCalculator.Calculate(Input(terms, scripts: 700, discount: 10m, tax: 16m));

        Assert.Equal(
            [(InvoiceLineKind.BaseFee, 10_000m), (InvoiceLineKind.ExtraScripts, 2_500m), (InvoiceLineKind.MinimumCharge, 7_500m), (InvoiceLineKind.Discount, -2_000m), (InvoiceLineKind.Tax, 2_880m)],
            result.Lines.Select(line => (line.Kind, line.Amount)));

        Assert.Equal((18_000m, 2_880m, 20_880m), (result.Net, result.Tax, result.Total));
    }

    [Fact]
    public void OnlyTheBaseFeeIsReducedForAPartPeriod()
    {
        var result = InvoiceCalculator.Calculate(Input(PerScript, scripts: 600, periodDays: 30, activeDays: 10));

        Assert.Equal([3_333.33m, 1_250m], result.Lines.Select(line => line.Amount));
    }

    [Fact]
    public void CostPlusAddsTheMarkupToTheCost()
    {
        Assert.Equal([1_000m, 150m], InvoiceCalculator.Calculate(Input(CostPlus, cost: 100m)).Lines.Select(line => line.Amount));
    }

    [Fact]
    public void AnUnknownCostAddsNoUsageLine()
    {
        Assert.DoesNotContain(InvoiceCalculator.Calculate(Input(CostPlus, cost: null)).Lines, line => line.Kind == InvoiceLineKind.Usage);
    }

    [Fact]
    public void ZeroRatedTaxIsALineButUnknownTaxIsNot()
    {
        Assert.Contains(InvoiceCalculator.Calculate(Input(PerScript, tax: 0m)).Lines, line => line is { Kind: InvoiceLineKind.Tax, Amount: 0m });
        Assert.DoesNotContain(InvoiceCalculator.Calculate(Input(PerScript, tax: null)).Lines, line => line.Kind == InvoiceLineKind.Tax);
    }

    [Theory]
    [InlineData(0.005, 0.01)]
    [InlineData(0.015, 0.02)]
    [InlineData(0.0149, 0.01)]
    public void EachLineIsRoundedHalfAwayFromZero(decimal price, decimal expected)
    {
        var terms = PerScript with
        {
            BaseFee = 0m,
            IncludedScripts = 0,
            ExtraScriptPrice = price
        };

        Assert.Equal(expected, InvoiceCalculator.Calculate(Input(terms, scripts: 1)).Total);
    }

    [Fact]
    public void TheTotalIsTheSumOfTheRoundedLines()
    {
        var result = InvoiceCalculator.Calculate(Input(PerScript with
        {
            BaseFee = 0.05m,
            ExtraScriptPrice = 0.333m,
            IncludedScripts = 0
        }, scripts: 1, discount: 15m, tax: 16m));

        Assert.Equal(result.Lines.Sum(line => line.Amount), result.Total);
        Assert.All(result.Lines, line => Assert.Equal(line.Amount, Math.Round(line.Amount, 2)));
    }

    [Fact]
    public void AMarkupIsNotAMargin()
    {
        Assert.Equal(33.33m, Math.Round(InvoiceCalculator.MarginPercent(150m, 100m)!.Value, 2));
        Assert.Equal(-100m, InvoiceCalculator.MarginPercent(50m, 100m));
        Assert.Null(InvoiceCalculator.MarginPercent(0m, 100m));
    }

    private static InvoiceInput Input(InvoiceTerms terms, int scripts = 0, decimal discount = 0m, decimal? tax = null, decimal? cost = null, int periodDays = 30, int activeDays = 30)
    {
        return new InvoiceInput(terms, periodDays, activeDays, scripts, discount, cost, tax);
    }
}
