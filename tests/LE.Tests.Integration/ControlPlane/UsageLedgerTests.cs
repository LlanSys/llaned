using LE.Application.Features.ControlPlane.Billing;
using LE.Domain.Features.ControlPlane.Billing;
using LE.Domain.Features.ControlPlane.Billing.Entities;
using LE.Domain.Features.ControlPlane.Billing.Enums;
using LE.Persistence.Features.ControlPlane.DataContext;
using LE.Tests.Integration.TestFixtures;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace LE.Tests.Integration.ControlPlane;

[Collection("Starter API")]
public sealed class UsageLedgerTests(LlanEdWebApplicationFactory factory)
{
    private static readonly UsageCall Page = new("AwsTextract", "detect-document-text", UsageUnits.Page, 1);

    private IUsageRecorder Recorder => factory.Services.GetRequiredService<IUsageRecorder>();

    [Theory]
    [InlineData("BedrockNova", "us.amazon.nova-2-lite-v1:0", "token", 0.33)]
    [InlineData("BedrockNova", "global.amazon.nova-2-lite-v1:0", "token", 0.30)]
    [InlineData("BedrockClaude", "eu.anthropic.claude-opus-5-5", "token", 4.4)]
    [InlineData("AwsTextract", "detect-document-text", "page", 1.5)]
    [InlineData("AzureDocumentIntelligence", "prebuilt-read", "page", 1.5)]
    [InlineData("BedrockNova", "amazon.some-new-model-v1:0", "token", null)]
    public async Task EveryDefaultModelHasAPriceAndAnUnknownOneHasNone(string provider, string model, string unit, double? expected)
    {
        var price = await factory.Services.GetRequiredService<IProviderPriceBook>().FindAsync(provider, model, unit,
            new DateTimeOffset(2026, 12, 25, 0, 0, 0, TimeSpan.Zero), CancellationToken.None);

        Assert.Equal((decimal?)expected, price?.InputPrice);
    }

    [Fact]
    public async Task ANewPriceAppliesFromItsStartDateAndLeavesRecordedCostsAlone()
    {
        var model = $"model-{Guid.CreateVersion7():N}";
        var start = DateTimeOffset.UtcNow.AddDays(-10);
        await AddPriceAsync(model, 1m, start);
        var id = await Recorder.StartAsync(Source(), 1, new UsageCall("Test", model, UsageUnits.Page, 1), CancellationToken.None);
        await AddPriceAsync(model, 9m, start.AddDays(5));
        await Recorder.SettleAsync(id, new UsageReading(2, 0, null), CancellationToken.None);

        var book = factory.Services.GetRequiredService<IProviderPriceBook>();
        Assert.Null(await book.FindAsync("test", model, UsageUnits.Page, start.AddDays(-1), CancellationToken.None));
        Assert.Equal(1m, (await book.FindAsync("test", model, UsageUnits.Page, start.AddDays(1), CancellationToken.None))!.InputPrice);
        Assert.Equal(9m, (await book.FindAsync("test", model, UsageUnits.Page, start.AddDays(6), CancellationToken.None))!.InputPrice);
        Assert.Equal(2m, (await EntryAsync(id)).Cost);
    }

    [Fact]
    public async Task TheSameCallIsNeverRecordedTwice()
    {
        var source = Source();
        await Recorder.StartAsync(source, 1, Page, CancellationToken.None);

        await Assert.ThrowsAsync<DbUpdateException>(() => Recorder.StartAsync(source, 1, Page, CancellationToken.None));
        await Recorder.StartAsync(source, 2, Page, CancellationToken.None);
    }

    [Fact]
    public async Task OnlyCallsLostForAnHourBecomeUnknown()
    {
        var lost = await Recorder.StartAsync(Source(), 1, Page, CancellationToken.None);
        var running = await Recorder.StartAsync(Source(), 1, Page, CancellationToken.None);

        await using (var scope = factory.Services.CreateAsyncScope())
        {
            await scope.ServiceProvider.GetRequiredService<ControlPlaneDBContext>().UsageCostEntries.Where(entry => entry.Id == lost)
                .ExecuteUpdateAsync(set => set.SetProperty(entry => entry.OccurredAt, DateTimeOffset.UtcNow.AddMinutes(-61)));
        }

        Assert.True(await Recorder.MarkUnansweredAsync(CancellationToken.None) >= 1);

        var entry = await EntryAsync(lost);
        Assert.Equal(UsageCostState.Unknown, entry.State);
        Assert.Equal(0.0015m, entry.Cost);
        Assert.Equal(UsageCostState.Started, (await EntryAsync(running)).State);
    }

    [Fact]
    public async Task HostsCountingTheSameScriptAtOnceAddItOnce()
    {
        var tenant = Guid.CreateVersion7();
        await factory.RegisterTenantAsync(tenant);
        var script = new GradedScript(Guid.CreateVersion7(), DateTimeOffset.UtcNow);

        var added = await Task.WhenAll(Enumerable.Range(0, 8).Select(_ => Recorder.CountScriptsAsync(tenant, [script], CancellationToken.None)));

        Assert.Equal(1, added.Sum());
    }

    private static UsageSource Source()
    {
        return new UsageSource(Guid.CreateVersion7(), UsageSources.IntakeScript, Guid.CreateVersion7(), Guid.CreateVersion7());
    }

    private async Task AddPriceAsync(string model, decimal price, DateTimeOffset from)
    {
        await using var scope = factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<ControlPlaneDBContext>();
        db.ProviderPrices.Add(new ProviderPrice
        {
            Provider = "Test",
            Model = model,
            Unit = UsageUnits.Page,
            InputPrice = price,
            PerQuantity = 1,
            Currency = "USD",
            EffectiveFrom = from
        });

        await db.SaveChangesAsync();
    }

    private async Task<UsageCostEntry> EntryAsync(Guid id)
    {
        await using var scope = factory.Services.CreateAsyncScope();
        return await scope.ServiceProvider.GetRequiredService<ControlPlaneDBContext>().UsageCostEntries.AsNoTracking().SingleAsync(entry => entry.Id == id);
    }
}
