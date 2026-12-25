using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using LE.Application.Features.Assessment.Booklets.Contracts;
using LE.Application.Features.Grading.Contracts;
using LE.Application.Features.Intake.Contracts;
using LE.Infrastructure.Features.Documents;
using LE.Infrastructure.Features.Intake.Reading;
using LE.SharedKernel.Dtos.Common;
using LE.SharedKernel.Features.AcademicRegistry.Common.Dtos;
using LE.SharedKernel.Features.AcademicRegistry;
using LE.SharedKernel.Features.AcademicRegistry.Offerings.Dtos;
using LE.SharedKernel.Features.AcademicRegistry.Rosters.Dtos;
using LE.SharedKernel.Features.Assessment;
using LE.SharedKernel.Features.Assessment.Exams.Dtos;
using LE.SharedKernel.Features.Assessment.Questions.Dtos;
using LE.SharedKernel.Features.Assessment.Schemes.Dtos;
using LE.SharedKernel.Features.Assessment.Sections.Dtos;
using LE.SharedKernel.Features.Grading;
using LE.SharedKernel.Features.Grading.Runs.Dtos;
using LE.SharedKernel.Features.Grading.Scripts.Dtos;
using LE.SharedKernel.Features.Intake;
using LE.SharedKernel.Features.Intake.Batches.Dtos;
using LE.SharedKernel.Features.Intake.Scripts.Dtos;
using LE.Tests.Integration.Features.AcademicRegistry;
using LE.Tests.Integration.TestFixtures;
using Microsoft.Extensions.DependencyInjection;
using UglyToad.PdfPig.Writer;

namespace LE.Tests.Integration.Features.Grading;

/// <summary>
/// Grading end to end with the Fake model: a batch that becomes ready is graded, re-graded after a scheme revision,
/// stopped by the cost guard and flagged on a refusal, behind the offering's row-level rule.
/// </summary>
[Collection("Starter API")]
public sealed partial class GradingApiTests(LlanEdWebApplicationFactory factory)
{
    private const string Root = "/api/v1/grading";
    private const string IntakeRoot = "/api/v1/intake";
    private const string Exams = "/api/v1/assessment/exams";
    private const string Lecturer = IntakeAccess.View + "," + IntakeAccess.Upload + "," + IntakeAccess.Resolve + "," + AssessmentAccess.View + ","
        + AssessmentAccess.Author + "," + AssessmentAccess.Publish + "," + GradingAccess.View + "," + GradingAccess.Run;

    private static readonly string[] Students = ["CSC/2026/101", "CSC/2026/102", "CSC/2026/103"];

    [Fact]
    public async Task AReadyBatchIsGradedWithCodeScoredObjectivesModelScoredEssaysAndReviewFlags()
    {
        var tenant = await RegisterAsync();
        var (_, examId, batchId) = await ReadyBatchAsync(tenant, "CAT 1", "Draw and explain a stack. [fake-diagram]", scripts: 2);
        using var lead = Client(tenant, TestStaff.Id(tenant, "lead-1"), Lecturer);

        var queued = Assert.Single((await SendAsync<AcademicPage<GradingRunSummaryResponse>>(lead, HttpMethod.Get, "/runs", null)).Items);
        Assert.Equal(batchId, queued.BatchId);
        Assert.Equal("BatchReady", queued.Trigger);
        Assert.Equal("Queued", queued.Status);
        Assert.Equal("Fake", queued.Provider);
        Assert.Equal(2, queued.TotalScripts);

        await GradeAsync(tenant);
        var run = await SendAsync<GradingRunDetailResponse>(lead, HttpMethod.Get, $"/runs/{queued.Id}", null);

        Assert.Equal("CompletedWithReview", run.Run.Status);
        Assert.Equal(2, run.Run.ReviewScripts);
        Assert.All(run.Scripts, script =>
        {
            Assert.Equal("NeedsReview", script.Status);
            Assert.Equal(12m, script.TotalMarks);
            Assert.Equal(12m, script.MaxMarks);
            Assert.Equal(1, script.ReviewCount);
            Assert.True(script.IsCurrent);
            Assert.False(string.IsNullOrWhiteSpace(script.StudentName));
        });

        Assert.Equal(2, run.Distribution.Single(bucket => bucket.From == 90m).Count);
        Assert.Equal(100m, run.Usage.AveragePercent);
        Assert.True(run.Usage.InputTokens > 0);

        var grade = await SendAsync<ScriptGradeDetailResponse>(lead, HttpMethod.Get, $"/scripts/{run.Scripts[0].Id}", null);
        Assert.Equal(["1", "2"], grade.Answers.Select(answer => answer.Label));
        var mcq = grade.Answers.Single(answer => answer.Label == "1");
        Assert.Equal("Deterministic", mcq.Method);
        Assert.Equal("A", mcq.ChosenOptions);
        Assert.Equal(2m, mcq.Score);
        Assert.False(mcq.NeedsReview);

        var essay = grade.Answers.Single(answer => answer.Label == "2");
        Assert.Equal("Model", essay.Method);
        Assert.True(essay.HasDiagram);
        Assert.True(essay.NeedsReview);
        Assert.Contains("diagram", essay.ReviewReason, StringComparison.Ordinal);
        Assert.Equal([6m, 4m], essay.Criteria.Select(criterion => criterion.Score));
        Assert.Equal("Fake", grade.Audit.Provider);
        Assert.Equal("fake-grader", grade.Audit.Model);
        Assert.StartsWith("g1-", grade.Audit.PromptVersion, StringComparison.Ordinal);

        var image = await lead.GetAsync($"{Root}/scripts/{grade.Grade.Id}/pages/1/image");
        Assert.Equal("image/png", image.Content.Headers.ContentType?.MediaType);
        Assert.Equal(HttpStatusCode.NotFound, (await lead.GetAsync($"{Root}/scripts/{grade.Grade.Id}/pages/99/image")).StatusCode);

        var regrade = await SendAsync<ScriptGradeSummaryResponse>(lead, HttpMethod.Post, $"/scripts/{grade.Grade.Id}/regrade", null);
        Assert.Equal("Pending", regrade.Status);
        Assert.Equal(HttpStatusCode.UnprocessableEntity, (await lead.PostAsync($"{Root}/scripts/{grade.Grade.Id}/regrade", null)).StatusCode);
        await GradeAsync(tenant);
        var history = await SendAsync<IReadOnlyList<ScriptGradeSummaryResponse>>(lead, HttpMethod.Get, $"/scripts/history/{grade.Grade.ScriptId}", null);
        Assert.Equal(2, history.Count);
        Assert.Equal(regrade.Id, Assert.Single(history, item => item.IsCurrent).Id);
        Assert.Equal("CompletedWithReview", (await SendAsync<GradingRunDetailResponse>(lead, HttpMethod.Get, $"/runs/{queued.Id}", null)).Run.Status);
        _ = examId;
    }

    [Fact]
    public async Task RevisingTheSchemeQueuesARegradeAndKeepsEarlierGradesAsHistory()
    {
        var tenant = await RegisterAsync();
        var (_, examId, batchId) = await ReadyBatchAsync(tenant, "CAT 2", "Compare stacks and queues.", scripts: 1);
        using var lead = Client(tenant, TestStaff.Id(tenant, "lead-1"), Lecturer);
        await GradeAsync(tenant);
        var first = Assert.Single((await SendAsync<AcademicPage<GradingRunSummaryResponse>>(lead, HttpMethod.Get, "/runs", null)).Items);
        Assert.Equal("Completed", first.Status);

        var exam = await SendToAsync<ExamDetailResponse>(lead, HttpMethod.Get, $"{Exams}/{examId}", null);
        var questions = exam.Sections.SelectMany(section => section.Questions).ToList();
        await SendToAsync<ExamDetailResponse>(lead, HttpMethod.Post, $"{Exams}/{examId}/scheme/revisions", new ReviseSchemeRequest
        {
            Reason = "Option B is also accepted.",
            Scheme = Scheme(questions)
        });

        var runs = (await SendAsync<AcademicPage<GradingRunSummaryResponse>>(lead, HttpMethod.Get, "/runs", null)).Items;
        var revised = Assert.Single(runs, run => run.Trigger == "SchemeRevised");
        Assert.Equal(2, revised.SchemeVersion);
        Assert.Equal(batchId, revised.BatchId);

        await GradeAsync(tenant);
        var detail = await SendAsync<GradingRunDetailResponse>(lead, HttpMethod.Get, $"/runs/{revised.Id}", null);
        Assert.Equal("Completed", detail.Run.Status);
        var script = Assert.Single(detail.Scripts);
        var history = await SendAsync<IReadOnlyList<ScriptGradeSummaryResponse>>(lead, HttpMethod.Get, $"/scripts/history/{script.ScriptId}", null);

        Assert.Equal([2, 1], history.Select(item => item.SchemeVersion));
        Assert.True(history[0].IsCurrent);
        Assert.False(history[1].IsCurrent);
    }

    [Fact]
    public async Task TheCostGuardPausesARunAndResumingFinishesIt()
    {
        var tenant = await RegisterAsync();
        await ReadyBatchAsync(tenant, "CAT 3", "Compare stacks and queues.", scripts: 3);
        using var lead = Client(tenant, TestStaff.Id(tenant, "lead-1"), Lecturer);
        var run = Assert.Single((await SendAsync<AcademicPage<GradingRunSummaryResponse>>(lead, HttpMethod.Get, "/runs", null)).Items);

        await GradeAsync(tenant);
        var paused = await SendAsync<GradingRunDetailResponse>(lead, HttpMethod.Get, $"/runs/{run.Id}", null);

        Assert.Equal("Paused", paused.Run.Status);
        Assert.Contains("run cost limit of $25", paused.Run.StatusDetail, StringComparison.Ordinal);
        Assert.Equal(2, paused.Run.GradedScripts);
        Assert.Single(paused.Scripts, script => script.Status == "Pending");
        Assert.Equal(25m, paused.Usage.MaxRunCostUsd);

        var resumed = await SendAsync<GradingRunDetailResponse>(lead, HttpMethod.Post, $"/runs/{run.Id}/resume", null);
        Assert.Equal("Running", resumed.Run.Status);
        await GradeAsync(tenant);
        var finished = await SendAsync<GradingRunDetailResponse>(lead, HttpMethod.Get, $"/runs/{run.Id}", null);
        Assert.Equal("Completed", finished.Run.Status);
        Assert.Equal(3, finished.Run.GradedScripts);
        Assert.Equal(HttpStatusCode.UnprocessableEntity, (await lead.PostAsync($"{Root}/runs/{run.Id}/cancel", null)).StatusCode);
    }

    [Fact]
    public async Task AnAnswerTheModelLeavesOutIsAskedForAgainAndItsCostIsRecorded()
    {
        var tenant = await RegisterAsync();
        await ReadyBatchAsync(tenant, "CAT 6", "Compare stacks and queues. [fake-omit]", scripts: 1);
        using var lead = Client(tenant, TestStaff.Id(tenant, "lead-1"), Lecturer);

        await GradeAsync(tenant);
        var run = Assert.Single((await SendAsync<AcademicPage<GradingRunSummaryResponse>>(lead, HttpMethod.Get, "/runs", null)).Items);
        Assert.Equal("Completed", run.Status);
        var detail = await SendAsync<GradingRunDetailResponse>(lead, HttpMethod.Get, $"/runs/{run.Id}", null);
        var script = Assert.Single(detail.Scripts);
        Assert.Equal(12m, script.TotalMarks);
        Assert.Equal(0, script.ReviewCount);

        // Two Fake calls of 300 output tokens each, at the test price of $1,250 per million.
        Assert.Equal(600, detail.Usage.OutputTokens);
        Assert.Equal(0.75m, run.EstimatedCostUsd);
    }

    [Fact]
    public async Task ARefusalLeavesEveryScriptNeedingReview()
    {
        var tenant = await RegisterAsync();
        await ReadyBatchAsync(tenant, "CAT 4 [fake-refuse]", "Compare stacks and queues.", scripts: 1);
        using var lead = Client(tenant, TestStaff.Id(tenant, "lead-1"), Lecturer);

        await GradeAsync(tenant);
        var run = Assert.Single((await SendAsync<AcademicPage<GradingRunSummaryResponse>>(lead, HttpMethod.Get, "/runs", null)).Items);
        Assert.Equal("CompletedWithReview", run.Status);
        var detail = await SendAsync<GradingRunDetailResponse>(lead, HttpMethod.Get, $"/runs/{run.Id}", null);
        var script = Assert.Single(detail.Scripts);
        Assert.Equal("NeedsReview", script.Status);
        Assert.Contains("declined", script.StatusDetail, StringComparison.Ordinal);
        Assert.Equal(0m, script.TotalMarks);
    }

    [Fact]
    public async Task TheBatchPickerSearchesAndIsNeverCrowdedOutByOtherLecturersBatches()
    {
        var tenant = await RegisterAsync();
        var (offeringId, _, batchId) = await ReadyBatchAsync(tenant, "CAT 6", "Compare stacks and queues.", scripts: 1);
        await PickerCrowd.AddAsync(factory, "IntakeBatches", batchId, await PickerCrowd.OtherOfferingAsync(factory, tenant, offeringId));

        using var lead = Client(tenant, TestStaff.Id(tenant, "lead-1"), Lecturer);
        var own = await SendAsync<AcademicPage<GradableBatchResponse>>(lead, HttpMethod.Get, "/runs/batches", null);
        var batch = Assert.Single(own.Items);
        Assert.Equal(batchId, batch.BatchId);
        Assert.Equal(1, batch.ReadyScripts);
        Assert.Equal(1, own.TotalRecords);
        Assert.Empty((await SendAsync<AcademicPage<GradableBatchResponse>>(lead, HttpMethod.Get, "/runs/batches?search=group%20b", null)).Items);

        // The seeded batch has a run, so it follows every batch still waiting for one.
        using var clerk = Client(tenant, "clerk-1", string.Join(',', GradingAccess.Permissions));
        var all = await SendAsync<AcademicPage<GradableBatchResponse>>(clerk, HttpMethod.Get, "/runs/batches", null);
        Assert.Equal(PickerCrowd.Size + 1, all.TotalRecords);
        Assert.Equal(ListPaging.DefaultPageSize, all.Items.Count);
        Assert.All(all.Items, item => Assert.False(item.HasRun));
        var last = await SendAsync<AcademicPage<GradableBatchResponse>>(clerk, HttpMethod.Get, $"/runs/batches?page={PickerCrowd.Size}", null);
        Assert.Equal(batchId, last.Items[^1].BatchId);
        var found = await SendAsync<AcademicPage<GradableBatchResponse>>(clerk, HttpMethod.Get, "/runs/batches?search=cat%206%20GROUP%20A", null);
        Assert.Equal(batchId, Assert.Single(found.Items).BatchId);
    }

    [Fact]
    public async Task UnassignedLecturersOtherTenantsAndUnentitledWorkspacesCannotReachRuns()
    {
        var tenant = await RegisterAsync();
        var (_, _, batchId) = await ReadyBatchAsync(tenant, "CAT 5", "Compare stacks and queues.", scripts: 1);
        using var lead = Client(tenant, TestStaff.Id(tenant, "lead-1"), Lecturer);
        var run = Assert.Single((await SendAsync<AcademicPage<GradingRunSummaryResponse>>(lead, HttpMethod.Get, "/runs", null)).Items);
        await GradeAsync(tenant);
        var gradeId = (await SendAsync<GradingRunDetailResponse>(lead, HttpMethod.Get, $"/runs/{run.Id}", null)).Scripts.Single().Id;

        using var stranger = Client(tenant, "stranger", string.Join(',', GradingAccess.View, GradingAccess.Run));
        Assert.Empty((await SendAsync<AcademicPage<GradingRunSummaryResponse>>(stranger, HttpMethod.Get, "/runs", null)).Items);
        Assert.Empty((await SendAsync<AcademicPage<GradableBatchResponse>>(stranger, HttpMethod.Get, "/runs/batches", null)).Items);
        Assert.Equal(HttpStatusCode.NotFound, (await stranger.GetAsync($"{Root}/runs/{run.Id}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await stranger.GetAsync($"{Root}/scripts/{gradeId}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await stranger.PostAsJsonAsync($"{Root}/runs", new StartGradingRunRequest { BatchId = batchId })).StatusCode);

        using var viewer = Client(tenant, TestStaff.Id(tenant, "lead-1"), GradingAccess.View);
        Assert.Equal(HttpStatusCode.Forbidden, (await viewer.PostAsJsonAsync($"{Root}/runs", new StartGradingRunRequest { BatchId = batchId })).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await viewer.PostAsync($"{Root}/scripts/{gradeId}/regrade", null)).StatusCode);

        using var clerk = Client(tenant, "clerk-1", string.Join(',', GradingAccess.Permissions));
        Assert.Equal(run.Id, (await SendAsync<GradingRunDetailResponse>(clerk, HttpMethod.Get, $"/runs/{run.Id}", null)).Run.Id);
        var batches = await SendAsync<AcademicPage<GradableBatchResponse>>(clerk, HttpMethod.Get, "/runs/batches", null);
        Assert.True(Assert.Single(batches.Items).HasRun);
        var manual = await SendAsync<GradingRunDetailResponse>(clerk, HttpMethod.Post, "/runs", new StartGradingRunRequest { BatchId = batchId });
        Assert.Equal("Manual", manual.Run.Trigger);
        Assert.Equal(HttpStatusCode.UnprocessableEntity, (await clerk.PostAsJsonAsync($"{Root}/runs", new StartGradingRunRequest { BatchId = batchId })).StatusCode);
        Assert.Equal("Cancelled", (await SendAsync<GradingRunDetailResponse>(clerk, HttpMethod.Post, $"/runs/{manual.Run.Id}/cancel", null)).Run.Status);

        var other = await RegisterAsync();
        using var outsider = Client(other, TestStaff.Id(tenant, "lead-1"), string.Join(',', GradingAccess.Permissions));
        Assert.Equal(HttpStatusCode.NotFound, (await outsider.GetAsync($"{Root}/runs/{run.Id}")).StatusCode);
        Assert.Empty((await SendAsync<AcademicPage<GradingRunSummaryResponse>>(outsider, HttpMethod.Get, "/runs", null)).Items);

        var withoutModule = Guid.CreateVersion7();
        await factory.RegisterTenantAsync(withoutModule, AcademicRegistryAccess.ModuleKey, AssessmentAccess.ModuleKey, IntakeAccess.ModuleKey);
        using var unentitled = Client(withoutModule, TestStaff.Id(tenant, "lead-1"), string.Join(',', GradingAccess.Permissions));
        Assert.Equal(HttpStatusCode.Forbidden, (await unentitled.GetAsync($"{Root}/runs")).StatusCode);
    }

    private async Task GradeAsync(Guid tenant)
    {
        var processor = factory.Services.GetRequiredService<IScriptGradingProcessor>();

        for (var pass = 0; pass < 10; pass++)
        {
            if (await processor.ProcessTenantAsync(tenant, CancellationToken.None) == 0)
            {
                return;
            }
        }
    }

    private async Task ProcessIntakeAsync(Guid tenant)
    {
        var processor = factory.Services.GetRequiredService<IIntakeScriptProcessor>();

        for (var pass = 0; pass < 10; pass++)
        {
            if (await processor.ProcessTenantAsync(tenant, CancellationToken.None) == 0)
            {
                return;
            }
        }
    }

    /// <summary>Publishes an exam, prints its booklets, uploads one per student and submits the batch, which becomes ready.</summary>
    private async Task<(Guid OfferingId, Guid ExamId, Guid BatchId)> ReadyBatchAsync(Guid tenant, string title, string essayStem, int scripts)
    {
        var (offeringId, examId) = await SeedPublishedExamAsync(tenant, title, essayStem);
        using var lead = Client(tenant, TestStaff.Id(tenant, "lead-1"), Lecturer);
        var booklets = await lead.GetByteArrayAsync($"{Exams}/{examId}/booklets");
        var batch = await SendToAsync<BatchDetailResponse>(lead, HttpMethod.Post, $"{IntakeRoot}/batches", new CreateBatchRequest
        {
            ExamId = examId,
            PaperKind = "Booklet",
            Venue = "Hall B",
            SittingDate = new DateOnly(2026, 12, 1),
            ExpectedScriptCount = scripts
        });

        foreach (var pdf in SplitByStudent(booklets).Take(scripts))
        {
            using var form = new MultipartFormDataContent();
            using var file = new ByteArrayContent(pdf);
            file.Headers.ContentType = new MediaTypeHeaderValue("application/pdf");
            form.Add(file, "File", "booklet.pdf");
            var upload = await lead.PostAsync($"{IntakeRoot}/batches/{batch.Summary.Id}/scripts", form);
            Assert.True(upload.IsSuccessStatusCode, await upload.Content.ReadAsStringAsync());
        }

        await ProcessIntakeAsync(tenant);
        var submitted = await SendToAsync<BatchDetailResponse>(lead, HttpMethod.Post, $"{IntakeRoot}/batches/{batch.Summary.Id}/submit", null);
        Assert.Equal("ReadyForGrading", submitted.Summary.Status);
        return (offeringId, examId, batch.Summary.Id);
    }

    private List<byte[]> SplitByStudent(byte[] booklets)
    {
        var signer = factory.Services.GetRequiredService<IBookletQrSigner>();
        var pages = new ScriptPdfReader(new PdfiumPageReader(), new ZXingQrReader()).Read(booklets, 150, 500);
        var groups = new List<List<int>>();

        foreach (var page in pages)
        {
            var payload = signer.Verify(page.QrText ?? string.Empty) ?? throw new InvalidOperationException($"Page {page.PageNumber} has no booklet QR.");

            if (payload.Page == 1)
            {
                groups.Add([]);
            }

            groups[^1].Add(page.PageNumber);
        }

        return groups.Select(group => PdfMerger.Merge([booklets], [group])).ToList();
    }

    private async Task<(Guid OfferingId, Guid ExamId)> SeedPublishedExamAsync(Guid tenant, string title, string essayStem)
    {
        await factory.CreateStaffAsync(tenant, "lead-1", "moderator-1");
        using var registry = Client(tenant, "registry-admin", string.Join(',', AcademicRegistryAccess.Permissions));
        var offering = await AcademicRegistryApiTests.CreateOfferingAsync(registry);
        var id = offering.Offering.Id;
        await AcademicRegistryApiTests.PostAsync<OfferingDetailResponse>(registry, $"/offerings/{id}/lecturers",
            new AssignLecturerRequest { UserId = TestStaff.Id(tenant, "lead-1"), Role = "Lead" });

        await AcademicRegistryApiTests.PostAsync<OfferingDetailResponse>(registry, $"/offerings/{id}/lecturers",
            new AssignLecturerRequest { UserId = TestStaff.Id(tenant, "moderator-1"), Role = "Moderator" });

        for (var index = 0; index < Students.Length; index++)
        {
            await AcademicRegistryApiTests.PostAsync<RosterEntryResponse>(registry, $"/offerings/{id}/roster/students",
                new EnrollStudentRequest { RegistrationNumber = Students[index], FullName = $"Student {index + 1}" });
        }

        using var lead = Client(tenant, TestStaff.Id(tenant, "lead-1"), Lecturer);
        using var moderator = Client(tenant, TestStaff.Id(tenant, "moderator-1"), AssessmentAccess.View + "," + AssessmentAccess.Moderate);
        var exam = await SendToAsync<ExamDetailResponse>(lead, HttpMethod.Post, Exams,
            new ExamRequest { CourseOfferingId = id, Title = title, Kind = "Cat", DurationMinutes = 60 });

        var examId = exam.Summary.Id;
        exam = await SendToAsync<ExamDetailResponse>(lead, HttpMethod.Post, $"{Exams}/{examId}/sections", new SectionRequest { Title = "Section A", Order = 1 });
        var sectionId = exam.Sections.Single().Id;
        await SendToAsync<ExamDetailResponse>(lead, HttpMethod.Post, $"{Exams}/{examId}/sections/{sectionId}/questions", new QuestionRequest
        {
            Number = "1",
            Order = 1,
            Type = "Mcq",
            Stem = "Which structure is LIFO?",
            MaxMarks = 2,
            Options = ["Stack", "Queue"]
        });

        exam = await SendToAsync<ExamDetailResponse>(lead, HttpMethod.Post, $"{Exams}/{examId}/sections/{sectionId}/questions", new QuestionRequest
        {
            Number = "2",
            Order = 2,
            Type = "Essay",
            Stem = essayStem,
            MaxMarks = 10
        });

        await SendToAsync<ExamDetailResponse>(lead, HttpMethod.Put, $"{Exams}/{examId}/scheme", Scheme(exam.Sections.SelectMany(section => section.Questions).ToList()));
        await SendToAsync<ExamDetailResponse>(lead, HttpMethod.Post, $"{Exams}/{examId}/submit", new ExamWorkflowRequest());
        await SendToAsync<ExamDetailResponse>(moderator, HttpMethod.Post, $"{Exams}/{examId}/approve", new ExamWorkflowRequest());
        await SendToAsync<ExamDetailResponse>(lead, HttpMethod.Post, $"{Exams}/{examId}/publish", new ExamWorkflowRequest());
        return (id, examId);
    }

    private static SchemeRequest Scheme(IReadOnlyList<QuestionResponse> questions)
    {
        var mcq = questions.Single(item => item.Number == "1").Id;
        var essay = questions.Single(item => item.Number == "2").Id;
        return new SchemeRequest
        {
            Answers =
            [
                new SchemeAnswerRequest { QuestionId = mcq, CorrectOptions = ["A"] },
                new SchemeAnswerRequest { QuestionId = essay, ModelAnswer = "Stacks are last in, first out; queues are first in, first out." }
            ],
            Criteria =
            [
                new RubricCriterionRequest { QuestionId = essay, Description = "Explains both structures", MaxMarks = 6 },
                new RubricCriterionRequest { QuestionId = essay, Description = "Compares their order", MaxMarks = 4 }
            ]
        };
    }

    private static Task<T> SendAsync<T>(HttpClient client, HttpMethod method, string path, object? body)
    {
        return SendToAsync<T>(client, method, Root + path, body);
    }

    private static async Task<T> SendToAsync<T>(HttpClient client, HttpMethod method, string path, object? body)
    {
        using var request = new HttpRequestMessage(method, path);

        if (body is not null)
        {
            request.Content = JsonContent.Create(body, body.GetType());
        }

        var response = await client.SendAsync(request);
        var text = await response.Content.ReadAsStringAsync();
        Assert.True(response.IsSuccessStatusCode, $"{method} {path}: {(int)response.StatusCode} {text}");
        var payload = await response.Content.ReadFromJsonAsync<AppResponse<T>>();
        return payload!.Data!;
    }

    private async Task<Guid> RegisterAsync()
    {
        var tenant = Guid.CreateVersion7();
        await factory.RegisterTenantAsync(tenant, AcademicRegistryAccess.ModuleKey, AssessmentAccess.ModuleKey, IntakeAccess.ModuleKey, GradingAccess.ModuleKey);
        return tenant;
    }

    private HttpClient Client(Guid tenant, string userId, string permissions)
    {
        var client = factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue(TestAuthHandler.AuthenticationScheme);
        client.DefaultRequestHeaders.Add("X-Test-TenantId", tenant.ToString());
        client.DefaultRequestHeaders.Add("X-Test-UserId", userId);
        client.DefaultRequestHeaders.Add("X-Test-Permissions", permissions);
        return client;
    }
}
