using LE.Application.Features.ControlPlane.Billing;
using LE.Application.Features.Grading.Contracts;
using LE.Domain.Features.ControlPlane.Billing.Entities;
using LE.Domain.Features.ControlPlane.Billing.Enums;
using LE.Infrastructure.Features.Grading.Models;
using LE.Infrastructure.Features.Grading.Processing;
using LE.Persistence.Features.ControlPlane.DataContext;
using LE.SharedKernel.Features.AcademicRegistry.Common.Dtos;
using LE.SharedKernel.Features.Grading.Runs.Dtos;
using LE.SharedKernel.Features.Grading.Scripts.Dtos;
using LE.Tests.Integration.TestFixtures;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace LE.Tests.Integration.Features.Grading;

/// <summary>The usage ledger behind grading: what LlanSys pays for each call, and the scripts a client is charged for.</summary>
public sealed partial class GradingApiTests
{
    [Fact]
    public async Task EachPaidCallIsRecordedAndAScriptIsCountedOnceHoweverOftenItIsGraded()
    {
        var tenant = await RegisterAsync();
        await ReadyBatchAsync(tenant, "Usage 1", "Compare stacks and queues. [fake-omit]", scripts: 1);
        await using var paid = Paid();
        await GradeAsync(paid, tenant);

        // The model left one answer out, so the script took two calls.
        var costs = await CostsAsync(tenant);
        Assert.Equal(2, costs.Count);
        Assert.All(costs, cost =>
        {
            Assert.Equal(UsageCostState.Settled, cost.State);
            Assert.Equal("bedrocknova", cost.Provider);
            Assert.Equal(Math.Round((cost.InputQuantity * 0.33m + 300 * 2.75m) / 1_000_000m, 8), cost.Cost);
            Assert.StartsWith("fake-", cost.RequestId, StringComparison.Ordinal);
        });

        var counted = Assert.Single(await CountedAsync(tenant));
        Assert.False(counted.IsHistorical);

        using var lead = Client(tenant, TestStaff.Id(tenant, "lead-1"), Lecturer);
        await SendAsync<ScriptGradeSummaryResponse>(lead, HttpMethod.Post, $"/scripts/{costs[0].SourceId}/regrade", null);
        await GradeAsync(paid, tenant);
        Assert.Equal(4, (await CostsAsync(tenant)).Count);
        Assert.Equal(counted.Id, Assert.Single(await CountedAsync(tenant)).Id);

        await ReconcileAsync(paid, tenant);
        Assert.Equal(4, (await CostsAsync(tenant)).Count);
        Assert.Single(await CountedAsync(tenant));
    }

    [Fact]
    public async Task ARefusedScriptCostsUsButIsNotChargedToTheClient()
    {
        var tenant = await RegisterAsync();
        await ReadyBatchAsync(tenant, "Usage 2 [fake-refuse]", "Compare stacks and queues.", scripts: 1);
        await using var paid = Paid();
        await GradeAsync(paid, tenant);
        await ReconcileAsync(paid, tenant);

        Assert.NotNull(Assert.Single(await CostsAsync(tenant)).Cost);
        Assert.Empty(await CountedAsync(tenant));
    }

    [Fact]
    public async Task TheDailyComparisonAddsWhatIsMissingAndNeverBillsEarlierGrades()
    {
        var tenant = await RegisterAsync();
        await ReadyBatchAsync(tenant, "Usage 3", "Compare stacks and queues.", scripts: 2);
        await using var paid = Paid();
        await GradeAsync(paid, tenant);
        var before = await CountedAsync(tenant);
        Assert.Equal(2, before.Count);

        // As if both scripts were never recorded, and one of them was graded before the ledger began.
        await using (var scope = factory.Services.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ControlPlaneDBContext>();
            await db.BillableUnitEntries.Where(entry => entry.TenantId == tenant).ExecuteDeleteAsync();
            await db.UsageCostEntries.Where(entry => entry.TenantId == tenant).ExecuteDeleteAsync();
            var old = before[0].SourceId;
            await db.Database.ExecuteSqlAsync($"""UPDATE "ScriptGrades" SET "GradedAt" = {new DateTimeOffset(2026, 1, 1, 0, 0, 0, TimeSpan.Zero)} WHERE "ScriptId" = {old}""");
        }

        await ReconcileAsync(paid, tenant);
        await ReconcileAsync(paid, tenant);

        var after = await CountedAsync(tenant);
        Assert.Equal(before.Select(entry => entry.SourceId).Order(), after.Select(entry => entry.SourceId).Order());
        Assert.True(after.Single(entry => entry.SourceId == before[0].SourceId).IsHistorical);
        Assert.False(after.Single(entry => entry.SourceId == before[1].SourceId).IsHistorical);

        var costs = await CostsAsync(tenant);
        Assert.Equal(2, costs.Count);
        Assert.All(costs, cost => Assert.True(cost is { IsHistorical: true, State: UsageCostState.Settled, Cost: > 0m }));
    }

    [Fact]
    public async Task ADemoWorkspaceHasCostsButIsNeverCharged()
    {
        var tenant = await RegisterAsync();
        await ReadyBatchAsync(tenant, "Usage 4", "Compare stacks and queues.", scripts: 1);

        await using (var scope = factory.Services.CreateAsyncScope())
        {
            await scope.ServiceProvider.GetRequiredService<ControlPlaneDBContext>().Tenants.Where(item => item.Id == tenant)
                .ExecuteUpdateAsync(set => set.SetProperty(item => item.IsDemo, true));
        }

        await using var paid = Paid();
        await GradeAsync(paid, tenant);
        await ReconcileAsync(paid, tenant);

        Assert.Single(await CostsAsync(tenant));
        Assert.Empty(await CountedAsync(tenant));
    }

    [Fact]
    public async Task NothingIsSentToTheModelWhileTheLedgerCannotBeWritten()
    {
        var tenant = await RegisterAsync();
        await ReadyBatchAsync(tenant, "Usage 5", "Compare stacks and queues.", scripts: 1);
        var model = new PaidStandIn(new FakeGradingModel(Microsoft.Extensions.Options.Options.Create(new LE.Infrastructure.Configuration.GradingSettings())));
        await using var broken = Paid(model, services =>
        {
            services.RemoveAll<IUsageRecorder>();
            services.AddSingleton<IUsageRecorder, UnavailableRecorder>();
        });

        // One pass only: the script waits a minute before it is due again.
        Assert.Equal(1, await broken.Services.GetRequiredService<IScriptGradingProcessor>().ProcessTenantAsync(tenant, CancellationToken.None));

        Assert.Equal(0, model.Calls);
        using var lead = Client(tenant, TestStaff.Id(tenant, "lead-1"), Lecturer);
        var run = Assert.Single((await SendAsync<AcademicPage<GradingRunSummaryResponse>>(lead, HttpMethod.Get, "/runs", null)).Items);
        var script = Assert.Single((await SendAsync<GradingRunDetailResponse>(lead, HttpMethod.Get, $"/runs/{run.Id}", null)).Scripts);
        Assert.Equal("Pending", script.Status);
        Assert.Contains("usage ledger", script.StatusDetail, StringComparison.Ordinal);
    }

    /// <summary>The same host with a model that charges: it answers like the Fake one but names a real provider and model.</summary>
    private WebApplicationFactory<Program> Paid(PaidStandIn? model = null, Action<IServiceCollection>? configure = null)
    {
        return factory.WithWebHostBuilder(builder => builder.ConfigureTestServices(services =>
        {
            services.RemoveAll<IGradingModel>();
            services.AddScoped<IGradingModel>(provider => new MeteredGradingModel(model ?? new PaidStandIn(provider.GetRequiredService<FakeGradingModel>()),
                provider.GetRequiredService<IUsageMeter>(), provider.GetRequiredService<IGradingConfiguration>()));

            configure?.Invoke(services);
        }));
    }

    private static async Task GradeAsync(WebApplicationFactory<Program> host, Guid tenant)
    {
        var processor = host.Services.GetRequiredService<IScriptGradingProcessor>();

        for (var pass = 0; pass < 10 && await processor.ProcessTenantAsync(tenant, CancellationToken.None) > 0; pass++)
        {
        }
    }

    private static async Task ReconcileAsync(WebApplicationFactory<Program> host, Guid tenant)
    {
        await using var scope = host.Services.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<GradingUsageReconciler>().ReconcileTenantAsync(tenant, CancellationToken.None);
    }

    private async Task<List<UsageCostEntry>> CostsAsync(Guid tenant)
    {
        await using var scope = factory.Services.CreateAsyncScope();
        return await scope.ServiceProvider.GetRequiredService<ControlPlaneDBContext>().UsageCostEntries.AsNoTracking()
            .Where(entry => entry.TenantId == tenant && entry.SourceType == UsageSources.ScriptGrade).OrderBy(entry => entry.Id).ToListAsync();
    }

    private async Task<List<BillableUnitEntry>> CountedAsync(Guid tenant)
    {
        await using var scope = factory.Services.CreateAsyncScope();
        return await scope.ServiceProvider.GetRequiredService<ControlPlaneDBContext>().BillableUnitEntries.AsNoTracking()
            .Where(entry => entry.TenantId == tenant).OrderBy(entry => entry.Id).ToListAsync();
    }

    private sealed class PaidStandIn(FakeGradingModel inner) : IGradingModel
    {
        private int _calls;

        public int Calls => _calls;

        public string Provider => "BedrockNova";

        public string Model => "us.amazon.nova-2-lite-v1:0";

        public Task<GradingModelResult> GradeAsync(GradingModelRequest request, CancellationToken cancellationToken)
        {
            Interlocked.Increment(ref _calls);
            return inner.GradeAsync(request, cancellationToken);
        }
    }

    private sealed class UnavailableRecorder : IUsageRecorder
    {
        public Task<Guid> StartAsync(UsageSource source, int sequence, UsageCall call, CancellationToken cancellationToken)
        {
            throw new InvalidOperationException("The ledger is unavailable.");
        }

        public Task SettleAsync(Guid entryId, UsageReading reading, CancellationToken cancellationToken)
        {
            throw new InvalidOperationException("The ledger is unavailable.");
        }

        public Task<int> MarkUnansweredAsync(CancellationToken cancellationToken)
        {
            throw new InvalidOperationException("The ledger is unavailable.");
        }

        public Task<int> CountScriptsAsync(Guid tenantId, IReadOnlyCollection<GradedScript> scripts, CancellationToken cancellationToken)
        {
            throw new InvalidOperationException("The ledger is unavailable.");
        }

        public Task<int> ImportGradingCostsAsync(Guid tenantId, IReadOnlyCollection<PastGradingCost> grades, CancellationToken cancellationToken)
        {
            throw new InvalidOperationException("The ledger is unavailable.");
        }
    }
}
