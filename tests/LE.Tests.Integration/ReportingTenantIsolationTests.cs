using LE.Domain.Features.Reporting.Marksheets.Entities;
using LE.Domain.Features.Reporting.Results;
using LE.Domain.Features.Reporting.Settings.Entities;
using LE.Domain.Features.Reporting.Settings.Enums;
using LE.Domain.Shared.Contracts.Common;
using LE.Persistence.Features.Reporting.DataContext;
using LE.Tests.Integration.TestFixtures;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace LE.Tests.Integration;

public abstract class ReportingTenantIsolationTests<TFixture> : IClassFixture<TFixture> where TFixture : DbFixture
{
    private readonly DbContextOptions<ReportingDBContext> _options;

    protected ReportingTenantIsolationTests(TFixture fixture)
    {
        ArgumentNullException.ThrowIfNull(fixture);
        _options = new DbContextOptionsBuilder<ReportingDBContext>().UseNpgsql(fixture.GetConnectionString()).Options;
    }

    /// <summary>The same settings in two workspaces neither clash nor show to the other.</summary>
    [Fact]
    public async Task MarksheetsAndSettingsAreVisibleOnlyToTheOwningTenant()
    {
        var tenant = new TestTenantProvider();
        var actor = new TestActorProvider();
        var offeringId = Guid.CreateVersion7();

        for (var workspace = 0; workspace < 2; workspace++)
        {
            tenant.TenantId = Guid.CreateVersion7();

            await using (var context = new ReportingDBContext(_options, TimeProvider.System, tenant, actor))
            {
                await context.Database.EnsureCreatedAsync();
                Assert.Empty(await context.Set<WeightingRule>().ToListAsync());
                Assert.Empty(await context.Set<GradeScale>().ToListAsync());
                Assert.Empty(await context.Set<OfferingExamExclusion>().ToListAsync());
                Assert.Empty(await context.Set<IssuedMarksheet>().ToListAsync());

                context.Add(WeightingRule.Create(WeightingScope.Workspace, Guid.Empty, 40));
                context.Add(GradeScale.Create(GradeScaleScope.Level, "Degree", GradingScale.StartingFor("Degree")));
                context.Add(OfferingExamExclusion.Create(offeringId, offeringId));
                context.Add(IssuedMarksheet.Create(offeringId, 1, "lead-1", DateTimeOffset.UtcNow, "ABC", "{}"));
                await context.SaveChangesAsync();
            }

            await using (var context = new ReportingDBContext(_options, TimeProvider.System, tenant, actor))
            {
                Assert.Single(await context.Set<WeightingRule>().ToListAsync());
                Assert.Equal(5, Assert.Single(await context.Set<GradeScale>().ToListAsync()).Scale.Bands.Count);
                Assert.Single(await context.Set<OfferingExamExclusion>().ToListAsync());
                Assert.Single(await context.Set<IssuedMarksheet>().ToListAsync());
            }
        }
    }

    private sealed class TestTenantProvider : ICurrentTenantProvider
    {
        public Guid TenantId
        {
            get; set;
        }
    }

    private sealed class TestActorProvider : ICurrentActorProvider
    {
        public string ActorId => "TestActor";
    }
}
