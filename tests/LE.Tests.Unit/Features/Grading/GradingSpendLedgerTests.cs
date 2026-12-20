using LE.Infrastructure.Features.Grading.Processing;

namespace LE.Tests.Unit.Features.Grading;

public sealed class GradingSpendLedgerTests
{
    private static readonly Guid Run = Guid.CreateVersion7();
    private static readonly Guid Script = Guid.CreateVersion7();
    private static readonly Guid Other = Guid.CreateVersion7();

    [Fact]
    public async Task AnExtraCallCountsSavedSpendThisScriptAndOtherReservations()
    {
        using var ledger = new GradingSpendLedger(25m, null);
        ledger.Reserve(Script, Run, 5m);
        ledger.Reserve(Other, Run, 5m);

        // 10 saved + 5 for the other script + 4 already spent here + 6 = exactly 25.
        Assert.Null(await ExtendAsync(ledger, Script, 4m, 6m, savedRun: 10m));
        Assert.Contains("run cost limit of $25", await ExtendAsync(ledger, Script, 4m, 6.01m, savedRun: 10m), StringComparison.Ordinal);
    }

    [Fact]
    public async Task TheMonthlyBudgetCountsOtherRunsToo()
    {
        using var ledger = new GradingSpendLedger(25m, 100m);
        ledger.Reserve(Script, Run, 5m);
        ledger.Reserve(Other, Guid.CreateVersion7(), 5m);

        Assert.Null(await ExtendAsync(ledger, Script, 1m, 5m, savedMonth: 89m));
        Assert.Contains("monthly grading budget of $100", await ExtendAsync(ledger, Script, 1m, 5m, savedMonth: 90m), StringComparison.Ordinal);
    }

    [Fact]
    public async Task TwoScriptsCannotBothTakeTheLastOfALimit()
    {
        using var ledger = new GradingSpendLedger(25m, null);
        ledger.Reserve(Script, Run, 5m);
        ledger.Reserve(Other, Run, 5m);

        var answers = await Task.WhenAll(ExtendAsync(ledger, Script, 5m, 8m), ExtendAsync(ledger, Other, 5m, 8m));
        Assert.Single(answers, answer => answer is null);

        // Once the first script's real cost is saved, its reservation no longer counts.
        var (done, waiting) = answers[0] is null ? (Script, Other) : (Other, Script);
        ledger.Release(done);
        Assert.Null(await ExtendAsync(ledger, waiting, 5m, 8m, savedRun: 10m));
    }

    [Fact]
    public async Task WithoutLimitsEveryExtraCallIsAllowed()
    {
        using var ledger = new GradingSpendLedger(null, null);
        Assert.Null(await ExtendAsync(ledger, Script, 500m, 500m, 1_000m, 1_000m));
    }

    private static Task<string?> ExtendAsync(
        GradingSpendLedger ledger,
        Guid script,
        decimal spent,
        decimal estimate,
        decimal savedRun = 0m,
        decimal savedMonth = 0m)
    {
        return ledger.TryExtendAsync(script, Run, spent, estimate, async token =>
        {
            await Task.Delay(5, token);
            return (savedRun, savedMonth);
        }, CancellationToken.None);
    }
}
