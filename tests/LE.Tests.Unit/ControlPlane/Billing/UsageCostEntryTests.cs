using LE.Domain.Features.ControlPlane.Billing;
using LE.Domain.Features.ControlPlane.Billing.Entities;
using LE.Domain.Features.ControlPlane.Billing.Enums;

namespace LE.Tests.Unit.ControlPlane.Billing;

public sealed class UsageCostEntryTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 25, 9, 0, 0, TimeSpan.Zero);

    [Fact]
    public void TheCostUsesThePriceCopiedWhenTheCallStarted()
    {
        var entry = Start(Price(0.33m, 2.75m, 1_000_000));
        Assert.Equal(UsageCostState.Started, entry.State);
        Assert.Null(entry.Cost);

        entry.Settle(10_000, 2_000, "req-1", Now);

        Assert.Equal(UsageCostState.Settled, entry.State);
        Assert.Equal(0.0088m, entry.Cost);
        Assert.Equal("USD", entry.Currency);
        Assert.Equal("req-1", entry.RequestId);
    }

    [Fact]
    public void ACallThatNeverReportedBackCarriesTheEstimate()
    {
        var entry = Start(Price(1m, 2m, 1_000));
        entry.MarkUnknown(Now);

        Assert.Equal(UsageCostState.Unknown, entry.State);
        Assert.Equal(0, entry.InputQuantity);
        Assert.Equal(0.2m, entry.Cost);
    }

    [Fact]
    public void ACallWithoutAPriceKeepsItsQuantitiesAndHasNoCost()
    {
        var entry = Start(null);
        entry.Settle(10, 20, null, Now);

        Assert.Equal((10, 20), (entry.InputQuantity, entry.OutputQuantity));
        Assert.Null(entry.Cost);
        Assert.Null(entry.ProviderPriceId);
    }

    [Fact]
    public void AnEntryIsCompletedOnlyOnce()
    {
        var entry = Start(null);
        entry.Settle(1, 1, null, Now);

        Assert.Throws<InvalidOperationException>(() => entry.Settle(2, 2, null, Now));
        Assert.Throws<InvalidOperationException>(() => entry.MarkUnknown(Now));
    }

    [Theory]
    [InlineData("us.amazon.nova-2-lite-v1:0", new[] { "us.amazon.nova-2-lite-v1", "amazon.nova-2-lite-v1" })]
    [InlineData("global.amazon.nova-2-lite-v1:0", new[] { "global.amazon.nova-2-lite-v1" })]
    [InlineData(" Claude-Opus-5-5 ", new[] { "claude-opus-5-5" })]
    public void ModelsAreLookedUpByTheirStoredKeyAndGlobalRoutingHasItsOwnPrice(string model, string[] expected)
    {
        Assert.Equal(expected, ProviderPriceKeys.Candidates(model));
    }

    private static UsageCostEntry Start(ProviderPrice? price)
    {
        return UsageCostEntry.Start(Guid.CreateVersion7(), "script-grade", Guid.CreateVersion7(), "key", "BedrockNova", "nova", UsageUnits.Token, 100, 50,
            price, Now);
    }

    private static ProviderPrice Price(decimal input, decimal output, int per)
    {
        return new ProviderPrice
        {
            Provider = "BedrockNova",
            Model = "nova",
            Unit = UsageUnits.Token,
            InputPrice = input,
            OutputPrice = output,
            PerQuantity = per,
            Currency = "USD"
        };
    }
}
