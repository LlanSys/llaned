using LE.Domain.Features.Grading.Runs.Entities;
using LE.Domain.Features.Grading.Runs.Enums;
using LE.Domain.Features.Grading.Scripts.Entities;
using LE.Domain.Features.Grading.Scripts.Enums;
using LE.Domain.Shared.Contracts.Common;
using LE.Persistence.Features.Grading.DataContext;
using LE.Tests.Integration.TestFixtures;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace LE.Tests.Integration;

public abstract class GradingTenantIsolationTests<TFixture> : IClassFixture<TFixture> where TFixture : DbFixture
{
    private readonly DbContextOptions<GradingDBContext> _options;

    protected GradingTenantIsolationTests(TFixture fixture)
    {
        ArgumentNullException.ThrowIfNull(fixture);
        _options = new DbContextOptionsBuilder<GradingDBContext>().UseNpgsql(fixture.GetConnectionString()).Options;
    }

    [Fact]
    public async Task RunsAndScriptGradesAreVisibleOnlyToTheOwningTenant()
    {
        var tenant = new TestTenantProvider { TenantId = Guid.CreateVersion7() };
        var actor = new TestActorProvider();
        Guid runId;

        await using (var context = new GradingDBContext(_options, TimeProvider.System, tenant, actor))
        {
            await context.Database.EnsureCreatedAsync();
            var run = NewRun();
            context.GradingRuns.Add(run);
            context.ScriptGrades.Add(NewGrade(run, Guid.CreateVersion7()));
            await context.SaveChangesAsync();
            runId = run.Id;
        }

        await using (var context = new GradingDBContext(_options, TimeProvider.System, tenant, actor))
        {
            Assert.Single(await context.GradingRuns.Where(item => item.Id == runId).ToListAsync());
            Assert.Single(await context.ScriptGrades.Where(item => item.RunId == runId).ToListAsync());
        }

        tenant.TenantId = Guid.CreateVersion7();

        await using (var context = new GradingDBContext(_options, TimeProvider.System, tenant, actor))
        {
            Assert.Empty(await context.GradingRuns.Where(item => item.Id == runId).ToListAsync());
            Assert.Empty(await context.ScriptGrades.Where(item => item.RunId == runId).ToListAsync());
        }
    }

    /// <summary>
    /// Regression for the computed-collection mapping bug: a reloaded grade must accept new answers and criterion
    /// scores, and a newer grade must supersede it, without spurious columns, relationships or conflicts.
    /// </summary>
    [Fact]
    public async Task ReloadedScriptGradesAcceptAnswersAndSupersession()
    {
        var tenant = new TestTenantProvider { TenantId = Guid.CreateVersion7() };
        var actor = new TestActorProvider();
        var scriptId = Guid.CreateVersion7();
        Guid runId;
        Guid firstId;

        await using (var context = new GradingDBContext(_options, TimeProvider.System, tenant, actor))
        {
            await context.Database.EnsureCreatedAsync();
            var run = NewRun();
            context.GradingRuns.Add(run);
            var grade = NewGrade(run, scriptId);
            context.ScriptGrades.Add(grade);
            await context.SaveChangesAsync();
            runId = run.Id;
            firstId = grade.Id;
        }

        await using (var context = new GradingDBContext(_options, TimeProvider.System, tenant, actor))
        {
            var grade = await Load(context, firstId);
            Grade(grade, 3m);
            var run = await context.GradingRuns.FirstAsync(item => item.Id == runId);
            run.Begin(DateTimeOffset.UtcNow);
            await context.SaveChangesAsync();
        }

        Guid secondId;

        await using (var context = new GradingDBContext(_options, TimeProvider.System, tenant, actor))
        {
            var first = await Load(context, firstId);
            Assert.Equal(ScriptGradeStatus.Graded, first.Status);
            Assert.True(first.IsCurrent);
            var answer = Assert.Single(first.Answers);
            Assert.Equal(2, answer.Criteria.Count);

            var run = await context.GradingRuns.FirstAsync(item => item.Id == runId);
            var second = NewGrade(run, scriptId);
            context.ScriptGrades.Add(second);
            first.Supersede();
            Grade(second, 4m);
            await context.SaveChangesAsync();
            secondId = second.Id;
        }

        await using (var context = new GradingDBContext(_options, TimeProvider.System, tenant, actor))
        {
            var current = await context.ScriptGrades.Where(item => item.ScriptId == scriptId && item.IsCurrent).ToListAsync();
            Assert.Equal(secondId, Assert.Single(current).Id);
            Assert.Equal(4m, (await Load(context, secondId)).TotalMarks);
            Assert.False((await Load(context, firstId)).IsCurrent);
        }
    }

    private static void Grade(ScriptGrade grade, decimal score)
    {
        var lease = Guid.CreateVersion7();
        var now = DateTimeOffset.UtcNow;
        Assert.True(grade.TryBeginGrading(lease, now, TimeSpan.FromMinutes(5), 3));
        var criteria = new List<CriterionScoreDraft>
        {
            new(0, "Defines the term", Math.Min(score, 2m), 2m, "Clear definition."),
            new(1, "Gives an example", Math.Max(0m, score - 2m), 3m, "One example.")
        };

        var answer = new AnswerGradeDraft(Guid.CreateVersion7(), null, "1", GradingMethod.Model, "A stack is LIFO.", null, score, 5m, 0.9m, false,
            "1", false, null, criteria);

        grade.RecordGrade(lease, 5m, [answer], null, new GradingAudit("Fake", "fake", "v1", "req-1", 100, 50, 0m, 10, null), now);
    }

    private static Task<ScriptGrade> Load(GradingDBContext context, Guid id)
    {
        return context.ScriptGrades.Include(item => item.Answers).ThenInclude(item => item.Criteria).AsSplitQuery().FirstAsync(item => item.Id == id);
    }

    private static GradingRun NewRun()
    {
        return GradingRun.Create(Guid.CreateVersion7(), Guid.CreateVersion7(), Guid.CreateVersion7(), 1, GradingTrigger.BatchReady, "Fake", "fake", 1,
            "lead-1", DateTimeOffset.UtcNow);
    }

    private static ScriptGrade NewGrade(GradingRun run, Guid scriptId)
    {
        return ScriptGrade.Create(run.Id, run.BatchId, run.ExamId, run.CourseOfferingId, scriptId, Guid.CreateVersion7(), "CSC/1", run.SchemeVersion, 2,
            DateTimeOffset.UtcNow.AddMinutes(-1));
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
