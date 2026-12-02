using LE.Domain.Features.Intake.Batches.Entities;
using LE.Domain.Features.Intake.Batches.Enums;
using LE.Domain.Features.Intake.Scripts.Entities;
using LE.Domain.Features.Intake.Scripts.Enums;
using LE.Domain.Shared.Contracts.Common;
using LE.Persistence.Features.Intake.DataContext;
using LE.Tests.Integration.TestFixtures;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace LE.Tests.Integration;

public abstract class IntakeTenantIsolationTests<TFixture> : IClassFixture<TFixture> where TFixture : DbFixture
{
    private readonly DbContextOptions<IntakeDBContext> _options;

    protected IntakeTenantIsolationTests(TFixture fixture)
    {
        ArgumentNullException.ThrowIfNull(fixture);
        _options = new DbContextOptionsBuilder<IntakeDBContext>().UseNpgsql(fixture.GetConnectionString()).Options;
    }

    [Fact]
    public async Task BatchesScriptsAndExceptionsAreVisibleOnlyToTheOwningTenant()
    {
        var tenant = new TestTenantProvider { TenantId = Guid.CreateVersion7() };
        var actor = new TestActorProvider();
        Guid batchId;

        await using (var context = new IntakeDBContext(_options, TimeProvider.System, tenant, actor))
        {
            await context.Database.EnsureCreatedAsync();
            var batch = NewBatch();
            context.IntakeBatches.Add(batch);
            var script = NewScript(batch.Id);
            var lease = Guid.CreateVersion7();
            script.TryBeginProcessing(lease, DateTimeOffset.UtcNow, TimeSpan.FromMinutes(5), 5);
            script.RecordUnsafe(lease, "Unsafe.", DateTimeOffset.UtcNow);
            context.Scripts.Add(script);
            await context.SaveChangesAsync();
            batchId = batch.Id;
        }

        await using (var context = new IntakeDBContext(_options, TimeProvider.System, tenant, actor))
        {
            Assert.Single(await context.IntakeBatches.Where(item => item.Id == batchId).ToListAsync());
            Assert.Single(await context.Scripts.Where(item => item.BatchId == batchId).ToListAsync());
            Assert.Single(await context.IntakeExceptions.Where(item => item.BatchId == batchId).ToListAsync());
        }

        tenant.TenantId = Guid.CreateVersion7();

        await using (var context = new IntakeDBContext(_options, TimeProvider.System, tenant, actor))
        {
            Assert.Empty(await context.IntakeBatches.Where(item => item.Id == batchId).ToListAsync());
            Assert.Empty(await context.Scripts.Where(item => item.BatchId == batchId).ToListAsync());
            Assert.Empty(await context.IntakeExceptions.Where(item => item.BatchId == batchId).ToListAsync());
        }
    }

    /// <summary>
    /// Regression for the Phase 2 mapping bug: computed collections must not become relationships. A reloaded
    /// script must accept new pages, answers and exceptions and save without spurious columns or conflicts.
    /// </summary>
    [Fact]
    public async Task ReloadedScriptsAcceptNewPagesAnswersAndExceptions()
    {
        var tenant = new TestTenantProvider { TenantId = Guid.CreateVersion7() };
        var actor = new TestActorProvider();
        var questionId = Guid.CreateVersion7();
        var studentId = Guid.CreateVersion7();
        Guid batchId;
        Guid scriptId;

        await using (var context = new IntakeDBContext(_options, TimeProvider.System, tenant, actor))
        {
            await context.Database.EnsureCreatedAsync();
            var batch = NewBatch();
            context.IntakeBatches.Add(batch);
            var script = NewScript(batch.Id);
            context.Scripts.Add(script);
            await context.SaveChangesAsync();
            batchId = batch.Id;
            scriptId = script.Id;
        }

        await using (var context = new IntakeDBContext(_options, TimeProvider.System, tenant, actor))
        {
            var script = await Load(context, scriptId);
            var lease = Guid.CreateVersion7();
            var now = DateTimeOffset.UtcNow;
            Assert.True(script.TryBeginProcessing(lease, now, TimeSpan.FromMinutes(5), 5));
            script.RecordScanClean(lease, "ClamAV", now);
            script.RecordPages(lease, [new PageReading(1, true, studentId, 1, "page-1"), new PageReading(2, true, studentId, 2, "page-2")]);
            script.Match(lease, studentId, "CSC/1", MatchMethod.Qr, now);
            script.RecordAnswers(lease, "Fake", [new AnswerReading(questionId, null, "1", "A stack is LIFO.", 0.4m, "2")], 0.6m, now);
            await context.SaveChangesAsync();
        }

        await using (var context = new IntakeDBContext(_options, TimeProvider.System, tenant, actor))
        {
            var script = await Load(context, scriptId);
            Assert.Equal(ScriptStatus.Exception, script.Status);
            Assert.Equal(2, script.Pages.Count);
            var exception = Assert.Single(script.OpenExceptions);
            script.VerifyAnswer(exception.Id, "A stack is last in, first out.", "lead-1", null, DateTimeOffset.UtcNow);
            var batch = await context.IntakeBatches.FirstAsync(item => item.Id == batchId);
            batch.Submit("lead-1", [script.Status], DateTimeOffset.UtcNow);
            await context.SaveChangesAsync();
        }

        await using (var context = new IntakeDBContext(_options, TimeProvider.System, tenant, actor))
        {
            var script = await Load(context, scriptId);
            Assert.Equal(ScriptStatus.Ready, script.Status);
            Assert.True(Assert.Single(script.Answers).IsCorrected);
            Assert.Equal(IntakeBatchStatus.ReadyForGrading, await context.IntakeBatches.Where(item => item.Id == batchId).Select(item => item.Status).SingleAsync());
        }
    }

    /// <summary>
    /// Phase 4b regression: window fields and student upload fields survive a reload, and a reloaded window and
    /// script can be extended, superseded and closed without spurious columns or conflicts.
    /// </summary>
    [Fact]
    public async Task ReloadedWindowsAndStudentUploadsCanBeExtendedSupersededAndClosed()
    {
        var tenant = new TestTenantProvider { TenantId = Guid.CreateVersion7() };
        var actor = new TestActorProvider();
        var studentId = Guid.CreateVersion7();
        var now = DateTimeOffset.UtcNow;
        Guid batchId;
        Guid firstId;
        Guid secondId;

        await using (var context = new IntakeDBContext(_options, TimeProvider.System, tenant, actor))
        {
            await context.Database.EnsureCreatedAsync();
            var window = IntakeBatch.CreateWindow(Guid.CreateVersion7(), Guid.CreateVersion7(), Guid.CreateVersion7(), 1, PaperKind.PlainPaper, 25,
                now.AddHours(-1), now.AddHours(1), 20, "lead-1", now);

            context.IntakeBatches.Add(window);
            var first = Script.CreateStudentUpload(window.Id, "first.pdf", $"intake/{Guid.CreateVersion7():N}/original.pdf", new string('D', 64), 2048, 3,
                studentId, false, "student-1", now);

            context.Scripts.Add(first);
            await context.SaveChangesAsync();
            batchId = window.Id;
            firstId = first.Id;
        }

        await using (var context = new IntakeDBContext(_options, TimeProvider.System, tenant, actor))
        {
            var window = await context.IntakeBatches.FirstAsync(item => item.Id == batchId);
            Assert.Equal(IntakeBatchSource.StudentSubmission, window.Source);
            Assert.Equal(20, window.GraceMinutes);
            window.ExtendWindow(now.AddHours(2), 30, now);
            var first = await Load(context, firstId);
            Assert.Equal(studentId, first.SubmittedByStudentId);
            first.Supersede("student-1", now);
            var second = Script.CreateStudentUpload(window.Id, "second.pdf", $"intake/{Guid.CreateVersion7():N}/original.pdf", new string('E', 64), 4096, 4,
                studentId, true, "student-1", now);

            context.Scripts.Add(second);
            await context.SaveChangesAsync();
            secondId = second.Id;
        }

        await using (var context = new IntakeDBContext(_options, TimeProvider.System, tenant, actor))
        {
            var window = await context.IntakeBatches.FirstAsync(item => item.Id == batchId);
            Assert.Equal(30, window.GraceMinutes);
            Assert.Equal(ScriptStatus.Superseded, (await Load(context, firstId)).Status);
            Assert.True((await Load(context, secondId)).IsLate);
            var statuses = await context.Scripts.Where(item => item.BatchId == batchId).Select(item => item.Status).ToListAsync();
            window.CloseWindow("System", statuses, now);
            await context.SaveChangesAsync();
        }

        await using (var context = new IntakeDBContext(_options, TimeProvider.System, tenant, actor))
        {
            Assert.Equal(IntakeBatchStatus.Processing, await context.IntakeBatches.Where(item => item.Id == batchId).Select(item => item.Status).SingleAsync());
        }
    }

    private static Task<Script> Load(IntakeDBContext context, Guid scriptId)
    {
        return context.Scripts.Include(item => item.Pages).Include(item => item.Answers).Include(item => item.Exceptions)
            .AsSplitQuery().FirstAsync(item => item.Id == scriptId);
    }

    private static IntakeBatch NewBatch()
    {
        return IntakeBatch.Create(Guid.CreateVersion7(), Guid.CreateVersion7(), Guid.CreateVersion7(), 1, PaperKind.Booklet, "Hall A",
            new DateOnly(2026, 12, 1), 30, "lead-1");
    }

    private static Script NewScript(Guid batchId)
    {
        return Script.Create(batchId, "script.pdf", $"intake/{Guid.CreateVersion7():N}/original.pdf", new string('A', 64), 1024, 2, null, "lead-1",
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
