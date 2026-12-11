using LE.Domain.Features.Review.Batches.Entities;
using LE.Domain.Features.Review.Batches.Enums;
using LE.Domain.Features.Review.Offline.Entities;
using LE.Domain.Features.Review.Scripts.Entities;
using LE.Domain.Shared.Contracts.Common;
using LE.Persistence.Features.Review.DataContext;
using LE.Tests.Integration.TestFixtures;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace LE.Tests.Integration;

public abstract class ReviewTenantIsolationTests<TFixture> : IClassFixture<TFixture> where TFixture : DbFixture
{
    private readonly DbContextOptions<ReviewDBContext> _options;

    protected ReviewTenantIsolationTests(TFixture fixture)
    {
        ArgumentNullException.ThrowIfNull(fixture);
        _options = new DbContextOptionsBuilder<ReviewDBContext>().UseNpgsql(fixture.GetConnectionString()).Options;
    }

    [Fact]
    public async Task ReviewsAreVisibleOnlyToTheOwningTenant()
    {
        var tenant = new TestTenantProvider { TenantId = Guid.CreateVersion7() };
        var (batch, script) = await SeedAsync(tenant);

        await using (var context = Context(tenant))
        {
            Assert.Single(await context.BatchReviews.Where(item => item.Id == batch.Id).ToListAsync());
            Assert.Single(await context.ScriptReviews.Where(item => item.Id == script.Id).ToListAsync());
            Assert.Single(await context.AnswerReviews.Where(item => item.ScriptReviewId == script.Id).ToListAsync());
            Assert.Single(await context.ReviewContributors.Where(item => item.BatchReviewId == batch.Id).ToListAsync());
            Assert.Single(await context.ReviewActions.Where(item => item.BatchReviewId == batch.Id).ToListAsync());
        }

        tenant.TenantId = Guid.CreateVersion7();

        await using (var context = Context(tenant))
        {
            Assert.Empty(await context.BatchReviews.Where(item => item.Id == batch.Id).ToListAsync());
            Assert.Empty(await context.ScriptReviews.Where(item => item.Id == script.Id).ToListAsync());
            Assert.Empty(await context.AnswerReviews.Where(item => item.ScriptReviewId == script.Id).ToListAsync());
            Assert.Empty(await context.ReviewContributors.Where(item => item.BatchReviewId == batch.Id).ToListAsync());
            Assert.Empty(await context.ReviewActions.Where(item => item.BatchReviewId == batch.Id).ToListAsync());
        }
    }

    [Fact]
    public async Task OfflineRecordsAreVisibleOnlyToTheOwningTenant()
    {
        var tenant = new TestTenantProvider { TenantId = Guid.CreateVersion7() };
        var (batch, script) = await SeedAsync(tenant);
        var now = DateTimeOffset.UtcNow;
        var tokenHash = Hash();
        var device = OfflineDevice.Register("lead-1", "Chrome on Windows", tokenHash, now);
        var checkout = OfflineCheckout.Issue(batch.Id, "lead-1", "Chrome on Windows", Hash(), now);

        await using (var context = Context(tenant))
        {
            context.OfflineDevices.Add(device);
            context.OfflineCheckouts.Add(checkout);
            context.OfflineAuditEntries.Add(OfflineAuditEntry.NoticeAccepted("lead-1", now));
            context.OfflineMarkingBlocks.Add(OfflineMarkingBlock.Create("assistant-1", "admin-1", null, now));
            context.OfflineSyncReceipts.Add(OfflineSyncReceipt.Record(checkout.Id, "key-1", script.Id, "v1", now));
            await context.SaveChangesAsync();
        }

        await using (var context = Context(tenant))
        {
            Assert.Single(await context.OfflineDevices.Where(item => item.TokenHash == tokenHash).ToListAsync());
            Assert.Single(await context.OfflineCheckouts.Where(item => item.Id == checkout.Id).ToListAsync());
            Assert.Single(await context.OfflineSyncReceipts.Where(item => item.CheckoutId == checkout.Id).ToListAsync());
        }

        // A device token from one workspace finds nothing in another, so it cannot sign in there.
        tenant.TenantId = Guid.CreateVersion7();

        await using (var context = Context(tenant))
        {
            Assert.Empty(await context.OfflineDevices.Where(item => item.TokenHash == tokenHash).ToListAsync());
            Assert.Empty(await context.OfflineCheckouts.Where(item => item.Id == checkout.Id).ToListAsync());
            Assert.Empty(await context.OfflineSyncReceipts.Where(item => item.CheckoutId == checkout.Id).ToListAsync());
            Assert.Empty(await context.OfflineAuditEntries.Where(item => item.UserId == "lead-1").ToListAsync());
            Assert.Empty(await context.OfflineMarkingBlocks.Where(item => item.UserId == "assistant-1").ToListAsync());
        }
    }

    [Fact]
    public async Task ABatchHasOneReview()
    {
        var tenant = new TestTenantProvider { TenantId = Guid.CreateVersion7() };
        var (batch, _) = await SeedAsync(tenant);

        await using var context = Context(tenant);
        context.BatchReviews.Add(BatchReview.Create(batch.BatchId, batch.ExamId, batch.CourseOfferingId, 1));
        await Assert.ThrowsAsync<DbUpdateException>(() => context.SaveChangesAsync());
    }

    [Fact]
    public async Task TwoPeopleSavingDifferentAnswersOfOneScriptConflict()
    {
        var tenant = new TestTenantProvider { TenantId = Guid.CreateVersion7() };
        var (_, script) = await SeedAsync(tenant);

        await using var first = Context(tenant);
        await using var second = Context(tenant);
        var mine = await first.ScriptReviews.Include(item => item.Answers).FirstAsync(item => item.Id == script.Id);
        var theirs = await second.ScriptReviews.Include(item => item.Answers).FirstAsync(item => item.Id == script.Id);

        mine.SaveAnswer(mine.Answers.First().Id, 3m, null, "Good");
        await first.SaveChangesAsync();

        theirs.SaveAnswer(theirs.Answers.First().Id, 3m, null, "Good");
        await Assert.ThrowsAsync<DbUpdateConcurrencyException>(() => second.SaveChangesAsync());
    }

    private async Task<(BatchReview Batch, ScriptReview Script)> SeedAsync(TestTenantProvider tenant)
    {
        await using var context = Context(tenant);
        await context.Database.EnsureCreatedAsync();
        var batch = BatchReview.Create(Guid.CreateVersion7(), Guid.CreateVersion7(), Guid.CreateVersion7(), 1);
        batch.RecordMarking("lead-1", ReviewActionKind.AnswerSaved, "CSC/1", null, DateTimeOffset.UtcNow);
        var answer = new AnswerReviewSource(Guid.CreateVersion7(), null, "1", 5m, 3m, false);
        var source = new ScriptReviewSource(Guid.CreateVersion7(), Guid.CreateVersion7(), "CSC/1", 2, Guid.CreateVersion7(), 1, 5m, [answer]);
        var script = ScriptReview.Create(batch.Id, source);
        context.BatchReviews.Add(batch);
        context.ScriptReviews.Add(script);
        await context.SaveChangesAsync();
        return (batch, script);
    }

    private static string Hash()
    {
        // A distinct value of the stored hash's length.
        return string.Concat(Guid.NewGuid().ToString("N"), Guid.NewGuid().ToString("N"))[..OfflineDevice.HashLength];
    }

    private ReviewDBContext Context(TestTenantProvider tenant)
    {
        return new ReviewDBContext(_options, TimeProvider.System, tenant, new TestActorProvider());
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
