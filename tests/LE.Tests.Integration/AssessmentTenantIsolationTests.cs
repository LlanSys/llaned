using LE.Domain.Features.Assessment.Exams.Entities;
using LE.Domain.Features.Assessment.Exams.Enums;
using LE.Domain.Features.Assessment.Questions.Entities;
using LE.Domain.Features.Assessment.Questions.Enums;
using LE.Domain.Shared.Contracts.Common;
using LE.Persistence.Features.Assessment.DataContext;
using LE.Tests.Integration.TestFixtures;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace LE.Tests.Integration;

public abstract class AssessmentTenantIsolationTests<TFixture> : IClassFixture<TFixture> where TFixture : DbFixture
{
    private readonly DbContextOptions<AssessmentDBContext> _options;

    protected AssessmentTenantIsolationTests(TFixture fixture)
    {
        ArgumentNullException.ThrowIfNull(fixture);
        _options = new DbContextOptionsBuilder<AssessmentDBContext>().UseNpgsql(fixture.GetConnectionString()).Options;
    }

    [Fact]
    public async Task ExamsAndTheirQuestionsAreVisibleOnlyToTheOwningTenant()
    {
        var tenant = new TestTenantProvider { TenantId = Guid.CreateVersion7() };
        var actor = new TestActorProvider();
        var otherTenant = Guid.CreateVersion7();
        Guid examId;

        await using (var context = new AssessmentDBContext(_options, TimeProvider.System, tenant, actor))
        {
            await context.Database.EnsureCreatedAsync();
            var exam = Exam.Create(Guid.CreateVersion7(), Guid.CreateVersion7(), "CAT 1", ExamKind.Cat, null, 60, null);
            var section = exam.AddSection("Section A", null, null);
            exam.AddQuestion(section.Id, new QuestionDraft("1", 1, QuestionType.ShortText, "Define a stack.", 5, [], []));
            context.Exams.Add(exam);
            await context.SaveChangesAsync();
            examId = exam.Id;
        }

        await using (var context = new AssessmentDBContext(_options, TimeProvider.System, tenant, actor))
        {
            Assert.Single(await context.Exams.Where(item => item.Id == examId).ToListAsync());
            Assert.Single(await context.Questions.Where(item => item.Stem == "Define a stack.").ToListAsync());
        }

        tenant.TenantId = otherTenant;

        await using (var context = new AssessmentDBContext(_options, TimeProvider.System, tenant, actor))
        {
            Assert.Empty(await context.Exams.Where(item => item.Id == examId).ToListAsync());
            Assert.Empty(await context.Questions.Where(item => item.Stem == "Define a stack.").ToListAsync());
        }
    }

    [Fact]
    public async Task ReloadedExamsAcceptNewSectionsAndQuestions()
    {
        var tenant = new TestTenantProvider { TenantId = Guid.CreateVersion7() };
        var actor = new TestActorProvider();
        Guid examId;

        await using (var context = new AssessmentDBContext(_options, TimeProvider.System, tenant, actor))
        {
            await context.Database.EnsureCreatedAsync();
            var exam = Exam.Create(Guid.CreateVersion7(), Guid.CreateVersion7(), "CAT 1", ExamKind.Cat, null, 60, null);
            context.Exams.Add(exam);
            await context.SaveChangesAsync();
            examId = exam.Id;
        }

        await using (var context = new AssessmentDBContext(_options, TimeProvider.System, tenant, actor))
        {
            var exam = await context.Exams.Include(item => item.Sections).ThenInclude(section => section.Questions).FirstAsync(item => item.Id == examId);
            var section = exam.AddSection("Section A", null, null);
            exam.AddQuestion(section.Id, new QuestionDraft("1", 1, QuestionType.Mcq, "Pick one.", 2, ["Stack", "Queue"], []));
            await context.SaveChangesAsync();
        }

        await using (var context = new AssessmentDBContext(_options, TimeProvider.System, tenant, actor))
        {
            Assert.Equal(2, await context.Exams.Where(item => item.Id == examId).Select(item => item.TotalMarks).SingleAsync());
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
