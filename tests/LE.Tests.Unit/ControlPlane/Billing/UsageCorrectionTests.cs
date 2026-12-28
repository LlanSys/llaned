using LE.Domain.Features.ControlPlane.Billing;
using LE.Domain.Features.ControlPlane.Billing.Entities;
using LE.Domain.Features.ControlPlane.Billing.Enums;

namespace LE.Tests.Unit.ControlPlane.Billing;

public sealed class UsageCorrectionTests
{
    private static readonly DateTimeOffset CalledAt = new(2026, 3, 1, 8, 0, 0, TimeSpan.Zero);
    private static readonly DateTimeOffset FixedAt = CalledAt.AddDays(3);

    [Fact]
    public void ACorrectionLeavesTheCallAloneAndAddsUpToTheRightCost()
    {
        var call = Call(priced: true);
        call.Settle(1_000_000, 0, "request", CalledAt);

        var added = call.Correct(0.25m, "USD", FixedAt);

        Assert.Equal(2m, call.Cost);
        Assert.Equal([UsageCostKind.Reversal, UsageCostKind.Correction], added.Select(entry => entry.Kind));
        Assert.Equal(0.25m, call.Cost + added.Sum(entry => entry.Cost));
        Assert.All(added, entry => Assert.Equal((call.Id, CalledAt, FixedAt, 0L), (entry.CorrectsEntryId, entry.OccurredAt, entry.CompletedAt, entry.InputQuantity)));
    }

    [Fact]
    public void ALostCallBecomesSettledOnceItsRealCostIsEntered()
    {
        var call = Call(priced: true);
        call.MarkUnknown(CalledAt);

        var added = call.Correct(0m, "USD", FixedAt);

        Assert.Equal(0m, call.Cost + added.Where(entry => entry.State == UsageCostState.Unknown).Sum(entry => entry.Cost));
        Assert.Equal(0m, Assert.Single(added, entry => entry.State == UsageCostState.Settled).Cost);
    }

    [Fact]
    public void AnUnpricedCallNeedsNoReversal()
    {
        var call = Call(priced: false);
        call.Settle(10, 0, null, CalledAt);

        Assert.Equal(UsageCostKind.Correction, Assert.Single(call.Correct(1m, "USD", FixedAt)).Kind);
    }

    [Fact]
    public void ARunningCallAndAReversalCannotBeCorrected()
    {
        var call = Call(priced: true);
        Assert.Throws<InvalidOperationException>(() => call.Correct(1m, "USD", FixedAt));
        call.Settle(1, 0, null, CalledAt);
        Assert.Throws<InvalidOperationException>(() => call.Correct(1m, "USD", FixedAt)[0].Correct(1m, "USD", FixedAt));
    }

    [Fact]
    public void ReversingAScriptTwiceChargesItAgain()
    {
        var script = new BillableUnitEntry { TenantId = Guid.NewGuid(), Unit = UsageUnits.ScriptGraded, SourceId = Guid.NewGuid(), OccurredAt = CalledAt, RecordedAt = CalledAt };
        var reversal = script.Reverse(FixedAt);
        var restored = reversal.Reverse(FixedAt);

        Assert.Equal((-1, script.Id, CalledAt), (reversal.Quantity, reversal.ReversesEntryId, reversal.OccurredAt));
        Assert.Equal(1, script.Quantity + reversal.Quantity + restored.Quantity);
    }

    private static UsageCostEntry Call(bool priced)
    {
        var price = priced
            ? new ProviderPrice { Provider = "test", Model = "model", Unit = UsageUnits.Token, InputPrice = 2m, PerQuantity = 1_000_000, Currency = "USD" }
            : null;

        return UsageCostEntry.Start(Guid.NewGuid(), "test", Guid.NewGuid(), "key", "test", "model", UsageUnits.Token, 100, 0, price, CalledAt);
    }
}
