using LE.Application.Features.ControlPlane.Billing;
using LE.Domain.Features.ControlPlane.Billing;
using LE.Domain.Features.ControlPlane.Billing.Entities;
using LE.Infrastructure.Configuration;
using LE.Infrastructure.Features.Grading;
using Microsoft.Extensions.Options;
using NSubstitute;

namespace LE.Tests.Unit.Features.Grading;

/// <summary>
/// The cost limits read the platform's provider prices. A model without a price uses the configured default, never zero.
/// How model ids match stored prices is covered by UsageCostEntryTests and, against the seeded prices, by UsageLedgerTests.
/// </summary>
public sealed class GradingPriceLookupTests
{
    private readonly IProviderPriceBook _prices = Substitute.For<IProviderPriceBook>();

    [Fact]
    public async Task TheStoredPriceIsConvertedToAMillionTokens()
    {
        Found(price: 0.00033m, output: 0.00275m, per: 1_000, currency: "USD");
        var price = await PriceAsync("BedrockNova");

        Assert.Equal(0.33m, price.InputPerMillion);
        Assert.Equal(2.75m, price.OutputPerMillion);
    }

    [Fact]
    public async Task AModelWithoutADollarPriceUsesTheDefault()
    {
        Assert.Equal(5m, (await PriceAsync("BedrockNova")).InputPerMillion);

        Found(price: 100m, output: 100m, per: 1_000_000, currency: "KES");
        Assert.Equal(5m, (await PriceAsync("BedrockNova")).InputPerMillion);
    }

    [Fact]
    public async Task TheFakeModelCostsNothing()
    {
        Assert.Equal(0m, (await PriceAsync("Fake")).OutputPerMillion);
    }

    private void Found(decimal price, decimal output, int per, string currency)
    {
        _prices.FindAsync(Arg.Any<string>(), Arg.Any<string>(), UsageUnits.Token, Arg.Any<DateTimeOffset>(), Arg.Any<CancellationToken>())
            .Returns(new ProviderPrice
            {
                Provider = "p",
                Model = "m",
                Unit = UsageUnits.Token,
                InputPrice = price,
                OutputPrice = output,
                PerQuantity = per,
                Currency = currency
            });
    }

    private Task<LE.Application.Features.Grading.Common.ModelPrice> PriceAsync(string provider)
    {
        return new GradingConfiguration(Options.Create(new GradingSettings()), _prices, TimeProvider.System)
            .PriceForAsync(provider, "model", CancellationToken.None);
    }
}
