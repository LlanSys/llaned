using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using LE.Application.Features.Assessment.Booklets.Contracts;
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
using LE.SharedKernel.Features.Intake;
using LE.SharedKernel.Features.Intake.Batches.Dtos;
using LE.SharedKernel.Features.Intake.Exceptions.Dtos;
using LE.SharedKernel.Features.Intake.Scripts.Dtos;
using LE.Tests.Integration.Features.AcademicRegistry;
using LE.Tests.Integration.TestFixtures;
using Microsoft.Extensions.DependencyInjection;
using QuestPDF.Fluent;
using QuestPDF.Infrastructure;
using UglyToad.PdfPig.Writer;

namespace LE.Tests.Integration.Features.Intake;

[Collection("Starter API")]
public sealed class IntakeApiTests(LlanEdWebApplicationFactory factory)
{
    private const string Root = "/api/v1/intake";
    private const string Exams = "/api/v1/assessment/exams";
    private const string Lecturer = IntakeAccess.View + "," + IntakeAccess.Upload + "," + IntakeAccess.Resolve + ","
        + AssessmentAccess.View + "," + AssessmentAccess.Author + "," + AssessmentAccess.Publish;
    private static readonly string[] Students = ["CSC/2026/001", "CSC/2026/002", "CSC/2026/003"];

    [Fact]
    public async Task BookletScriptsRoundTripToTheirStudentsAndTheBatchBecomesReadyForGrading()
    {
        var tenant = await RegisterAsync();
        var (_, examId) = await SeedPublishedExamAsync(tenant);
        using var lead = Client(tenant, TestStaff.Id(tenant, "lead-1"), Lecturer);
        var booklets = await lead.GetByteArrayAsync($"{Exams}/{examId}/booklets");
        var scripts = SplitByStudent(booklets);
        Assert.Equal(3, scripts.Count);

        var batch = await NewBatchAsync(lead, examId, expected: 3);
        Assert.Equal("Open", batch.Summary.Status);

        foreach (var (_, pdf) in scripts.Take(2))
        {
            await UploadAsync(lead, batch.Summary.Id, pdf, "booklet.pdf");
        }

        await ProcessAsync(tenant);
        var detail = await SendAsync<BatchDetailResponse>(lead, HttpMethod.Get, $"/batches/{batch.Summary.Id}", null);

        Assert.All(detail.Scripts, script =>
        {
            Assert.Equal("Ready", script.Status);
            Assert.Equal("Qr", script.MatchMethod);
        });

        Assert.Equal(scripts.Take(2).Select(item => item.Student).Order(), detail.Scripts.Select(script => script.StudentId!.Value).Order());
        Assert.Equal(2, detail.Checks.Received);
        Assert.Equal("CSC/2026/003", Assert.Single(detail.Checks.MissingStudents).RegistrationNumber);
        Assert.Empty(detail.Checks.Duplicates);

        var script = await SendAsync<ScriptDetailResponse>(lead, HttpMethod.Get, $"/scripts/{detail.Scripts[0].Id}", null);
        Assert.All(script.Pages, page => Assert.True(page.QrVerified && page.HasImage));
        Assert.Equal(["1", "2"], script.Answers.Select(answer => answer.Label));
        Assert.All(script.Answers, answer => Assert.Equal("Fake", answer.Extractor));
        var image = await lead.GetAsync($"{Root}/scripts/{script.Summary.Id}/pages/1/image");
        Assert.Equal("image/png", image.Content.Headers.ContentType?.MediaType);
        Assert.Equal("nosniff", image.Headers.GetValues("X-Content-Type-Options").Single());

        var submitted = await SendAsync<BatchDetailResponse>(lead, HttpMethod.Post, $"/batches/{batch.Summary.Id}/submit", null);
        Assert.Equal("ReadyForGrading", submitted.Summary.Status);
        var late = await UploadRawAsync(lead, batch.Summary.Id, scripts[2].Pdf, "late.pdf");
        Assert.Equal(HttpStatusCode.UnprocessableEntity, late.StatusCode);
    }

    [Fact]
    public async Task UnreadableScriptsQueueForAPersonAndResolvingThemReadiesTheBatch()
    {
        var tenant = await RegisterAsync();
        var (_, examId) = await SeedPublishedExamAsync(tenant);
        using var lead = Client(tenant, TestStaff.Id(tenant, "lead-1"), Lecturer);
        var batch = await NewBatchAsync(lead, examId, expected: 1);
        var uploaded = await UploadAsync(lead, batch.Summary.Id, PlainPdf("A handwritten script with no booklet codes."), "scan.pdf");

        await ProcessAsync(tenant);
        var queue = (await SendAsync<AcademicPage<ExceptionQueueItemResponse>>(lead, HttpMethod.Get, $"/batches/{batch.Summary.Id}/exceptions", null)).Items;
        var item = Assert.Single(queue);
        Assert.Equal("UnreadableQr", item.Exception.Kind);
        Assert.Contains((await SendAsync<AcademicPage<ExceptionQueueItemResponse>>(lead, HttpMethod.Get, "/exceptions", null)).Items,
            entry => entry.Exception.Id == item.Exception.Id);

        var submitted = await SendAsync<BatchDetailResponse>(lead, HttpMethod.Post, $"/batches/{batch.Summary.Id}/submit", null);
        Assert.Equal("NeedsAttention", submitted.Summary.Status);
        var student = submitted.Checks.MissingStudents.First();

        var offRoster = await lead.PostAsJsonAsync($"{Root}/exceptions/{item.Exception.Id}/resolve",
            new ResolveExceptionRequest { Action = "AssignStudent", StudentId = Guid.CreateVersion7() });

        Assert.Equal(HttpStatusCode.UnprocessableEntity, offRoster.StatusCode);

        var resolved = await SendAsync<ScriptDetailResponse>(lead, HttpMethod.Post, $"/exceptions/{item.Exception.Id}/resolve",
            new ResolveExceptionRequest { Action = "AssignStudent", StudentId = student.StudentId, Note = "Name written on the cover." });

        Assert.Equal("Matched", resolved.Summary.Status);
        Assert.Equal("Resolved", resolved.Summary.MatchMethod);

        await ProcessAsync(tenant);
        var script = await SendAsync<ScriptDetailResponse>(lead, HttpMethod.Get, $"/scripts/{uploaded.Id}", null);
        Assert.Equal("Ready", script.Summary.Status);
        Assert.Equal(student.RegistrationNumber, script.Summary.RegistrationNumber);
        var ready = await SendAsync<BatchDetailResponse>(lead, HttpMethod.Get, $"/batches/{batch.Summary.Id}", null);
        Assert.Equal("ReadyForGrading", ready.Summary.Status);
    }

    [Fact]
    public async Task ManifestsDuplicatesAndUnsafeFilesAreRefused()
    {
        var tenant = await RegisterAsync();
        var (offeringId, examId) = await SeedPublishedExamAsync(tenant);
        using var lead = Client(tenant, TestStaff.Id(tenant, "lead-1"), Lecturer);
        var draft = await SendExamAsync<ExamDetailResponse>(lead, HttpMethod.Post, string.Empty,
            new ExamRequest { CourseOfferingId = offeringId, Title = "Draft CAT", Kind = "Cat", DurationMinutes = 30 });

        var unpublished = await lead.PostAsJsonAsync($"{Root}/batches", Manifest(draft.Summary.Id, 1));
        Assert.Equal(HttpStatusCode.UnprocessableEntity, unpublished.StatusCode);

        var batch = await NewBatchAsync(lead, examId, expected: 2);
        var pdf = PlainPdf("Script one.");
        await UploadAsync(lead, batch.Summary.Id, pdf, "one.pdf");
        Assert.Equal(HttpStatusCode.UnprocessableEntity, (await UploadRawAsync(lead, batch.Summary.Id, pdf, "again.pdf")).StatusCode);
        Assert.Equal(HttpStatusCode.UnprocessableEntity,
            (await UploadRawAsync(lead, batch.Summary.Id, Encoding.ASCII.GetBytes("not a pdf at all"), "fake.pdf")).StatusCode);

        var unsafePdf = PlainPdf("Script two.").Concat(Encoding.ASCII.GetBytes("\n" + FakeFileScanner.UnsafeMarker + "\n")).ToArray();
        var quarantined = await UploadAsync(lead, batch.Summary.Id, unsafePdf, "two.pdf");
        await ProcessAsync(tenant);
        var script = await SendAsync<ScriptDetailResponse>(lead, HttpMethod.Get, $"/scripts/{quarantined.Id}", null);

        Assert.Equal("Exception", script.Summary.Status);
        Assert.Equal("MalwareDetected", Assert.Single(script.Exceptions).Kind);
        Assert.Empty(script.Pages);
        Assert.Empty(script.Answers);
        Assert.Equal(HttpStatusCode.UnprocessableEntity, (await lead.PostAsync($"{Root}/scripts/{quarantined.Id}/reprocess", null)).StatusCode);
    }

    [Fact]
    public async Task TheExamPickerSearchesAndIsNeverCrowdedOutByOtherLecturersExams()
    {
        var tenant = await RegisterAsync();
        var (offeringId, examId) = await SeedPublishedExamAsync(tenant);
        await PickerCrowd.AddAsync(factory, "Exams", examId, await PickerCrowd.OtherOfferingAsync(factory, tenant, offeringId));

        using var lead = Client(tenant, TestStaff.Id(tenant, "lead-1"), Lecturer);
        var own = await SendAsync<AcademicPage<IntakeExamOptionResponse>>(lead, HttpMethod.Get, "/batches/exams", null);
        Assert.Equal(examId, Assert.Single(own.Items).ExamId);
        Assert.Equal(1, own.TotalRecords);
        Assert.Equal(1, (await SendAsync<AcademicPage<IntakeExamOptionResponse>>(lead, HttpMethod.Get, "/batches/exams?search=cat%20csc%20301", null)).TotalRecords);
        Assert.Empty((await SendAsync<AcademicPage<IntakeExamOptionResponse>>(lead, HttpMethod.Get, "/batches/exams?search=group%20b", null)).Items);

        using var clerk = Client(tenant, "clerk-1", string.Join(',', IntakeAccess.Permissions));
        var all = await SendAsync<AcademicPage<IntakeExamOptionResponse>>(clerk, HttpMethod.Get, "/batches/exams", null);
        Assert.Equal(PickerCrowd.Size + 1, all.TotalRecords);
        Assert.Equal(ListPaging.DefaultPageSize, all.Items.Count);
        Assert.DoesNotContain(all.Items, item => item.ExamId == examId);
        var found = await SendAsync<AcademicPage<IntakeExamOptionResponse>>(clerk, HttpMethod.Get, "/batches/exams?search=algorithms%20GROUP%20A", null);
        Assert.Equal(examId, Assert.Single(found.Items).ExamId);

        using var stranger = Client(tenant, "stranger", Lecturer);
        Assert.Empty((await SendAsync<AcademicPage<IntakeExamOptionResponse>>(stranger, HttpMethod.Get, "/batches/exams", null)).Items);
    }

    [Fact]
    public async Task UnassignedLecturersOtherTenantsAndUnentitledWorkspacesCannotReachBatches()
    {
        var tenant = await RegisterAsync();
        var (_, examId) = await SeedPublishedExamAsync(tenant);
        using var lead = Client(tenant, TestStaff.Id(tenant, "lead-1"), Lecturer);
        var batch = await NewBatchAsync(lead, examId, expected: 1);

        using var stranger = Client(tenant, "stranger", Lecturer);
        Assert.Equal(HttpStatusCode.Forbidden, (await stranger.PostAsJsonAsync($"{Root}/batches", Manifest(examId, 1))).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await stranger.GetAsync($"{Root}/batches/{batch.Summary.Id}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await UploadRawAsync(stranger, batch.Summary.Id, PlainPdf("x"), "x.pdf")).StatusCode);
        Assert.Empty((await SendAsync<AcademicPage<BatchSummaryResponse>>(stranger, HttpMethod.Get, "/batches", null)).Items);

        using var clerk = Client(tenant, "clerk-1", string.Join(',', IntakeAccess.Permissions));
        Assert.Equal(batch.Summary.Id, (await SendAsync<BatchDetailResponse>(clerk, HttpMethod.Get, $"/batches/{batch.Summary.Id}", null)).Summary.Id);

        using var viewer = Client(tenant, TestStaff.Id(tenant, "lead-1"), IntakeAccess.View);
        Assert.Equal(HttpStatusCode.Forbidden, (await viewer.PostAsJsonAsync($"{Root}/batches", Manifest(examId, 1))).StatusCode);

        var other = await RegisterAsync();
        using var outsider = Client(other, TestStaff.Id(tenant, "lead-1"), string.Join(',', IntakeAccess.Permissions));
        Assert.Equal(HttpStatusCode.NotFound, (await outsider.GetAsync($"{Root}/batches/{batch.Summary.Id}")).StatusCode);
        Assert.Empty((await SendAsync<AcademicPage<BatchSummaryResponse>>(outsider, HttpMethod.Get, "/batches", null)).Items);

        var withoutModule = Guid.CreateVersion7();
        await factory.RegisterTenantAsync(withoutModule, AcademicRegistryAccess.ModuleKey, AssessmentAccess.ModuleKey);
        using var unentitled = Client(withoutModule, TestStaff.Id(tenant, "lead-1"), string.Join(',', IntakeAccess.Permissions));
        Assert.Equal(HttpStatusCode.Forbidden, (await unentitled.GetAsync($"{Root}/batches")).StatusCode);
    }

    private async Task ProcessAsync(Guid tenant)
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

    /// <summary>Splits a roster booklet PDF into one file per student, using each page's QR code to find the boundaries.</summary>
    private List<(Guid Student, byte[] Pdf)> SplitByStudent(byte[] booklets)
    {
        var signer = factory.Services.GetRequiredService<IBookletQrSigner>();
        var pages = new ScriptPdfReader(new PdfiumPageReader(), new ZXingQrReader()).Read(booklets, 150, 500);
        var groups = new List<(Guid Student, List<int> Pages)>();

        foreach (var page in pages)
        {
            var payload = signer.Verify(page.QrText ?? string.Empty) ?? throw new InvalidOperationException($"Page {page.PageNumber} has no booklet QR.");

            if (payload.Page == 1)
            {
                groups.Add((payload.StudentId, []));
            }

            groups[^1].Pages.Add(page.PageNumber);
        }

        return groups.Select(group => (group.Student, PdfMerger.Merge([booklets], [group.Pages]))).ToList();
    }

    private static byte[] PlainPdf(string text)
    {
        QuestPDF.Settings.License = LicenseType.Community;
        return Document.Create(container => container.Page(page => page.Content().Text(text))).GeneratePdf();
    }

    private static async Task<BatchDetailResponse> NewBatchAsync(HttpClient lead, Guid examId, int expected)
    {
        return await SendAsync<BatchDetailResponse>(lead, HttpMethod.Post, "/batches", Manifest(examId, expected));
    }

    private static CreateBatchRequest Manifest(Guid examId, int expected)
    {
        return new CreateBatchRequest
        {
            ExamId = examId,
            PaperKind = "Booklet",
            Venue = "Hall A",
            SittingDate = new DateOnly(2026, 12, 1),
            ExpectedScriptCount = expected
        };
    }

    private static async Task<ScriptSummaryResponse> UploadAsync(HttpClient client, Guid batchId, byte[] pdf, string name)
    {
        var response = await UploadRawAsync(client, batchId, pdf, name);
        var text = await response.Content.ReadAsStringAsync();
        Assert.True(response.IsSuccessStatusCode, $"upload: {(int)response.StatusCode} {text}");
        return (await response.Content.ReadFromJsonAsync<AppResponse<ScriptSummaryResponse>>())!.Data!;
    }

    private static async Task<HttpResponseMessage> UploadRawAsync(HttpClient client, Guid batchId, byte[] pdf, string name)
    {
        using var form = new MultipartFormDataContent();
        using var file = new ByteArrayContent(pdf);
        file.Headers.ContentType = new MediaTypeHeaderValue("application/pdf");
        form.Add(file, "File", name);
        return await client.PostAsync($"{Root}/batches/{batchId}/scripts", form);
    }

    private async Task<(Guid OfferingId, Guid ExamId)> SeedPublishedExamAsync(Guid tenant)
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
        var exam = await SendExamAsync<ExamDetailResponse>(lead, HttpMethod.Post, string.Empty,
            new ExamRequest { CourseOfferingId = id, Title = "CAT 1", Kind = "Cat", DurationMinutes = 60 });

        var examId = exam.Summary.Id;
        exam = await SendExamAsync<ExamDetailResponse>(lead, HttpMethod.Post, $"/{examId}/sections", new SectionRequest { Title = "Section A", Order = 1 });
        var sectionId = exam.Sections.Single().Id;
        await SendExamAsync<ExamDetailResponse>(lead, HttpMethod.Post, $"/{examId}/sections/{sectionId}/questions", new QuestionRequest
        {
            Number = "1",
            Order = 1,
            Type = "Mcq",
            Stem = "Which structure is LIFO?",
            MaxMarks = 2,
            Options = ["Stack", "Queue"]
        });

        exam = await SendExamAsync<ExamDetailResponse>(lead, HttpMethod.Post, $"/{examId}/sections/{sectionId}/questions", new QuestionRequest
        {
            Number = "2",
            Order = 2,
            Type = "Essay",
            Stem = "Compare stacks and queues.",
            MaxMarks = 10
        });

        var questions = exam.Sections.SelectMany(section => section.Questions).ToList();
        await SendExamAsync<ExamDetailResponse>(lead, HttpMethod.Put, $"/{examId}/scheme", new SchemeRequest
        {
            Answers =
            [
                new SchemeAnswerRequest { QuestionId = questions.Single(item => item.Number == "1").Id, CorrectOptions = ["A"] },
                new SchemeAnswerRequest { QuestionId = questions.Single(item => item.Number == "2").Id, ModelAnswer = "A balanced comparison." }
            ],
            Criteria = [new RubricCriterionRequest { QuestionId = questions.Single(item => item.Number == "2").Id, Description = "Comparison", MaxMarks = 10 }]
        });

        await SendExamAsync<ExamDetailResponse>(lead, HttpMethod.Post, $"/{examId}/submit", new ExamWorkflowRequest());
        await SendExamAsync<ExamDetailResponse>(moderator, HttpMethod.Post, $"/{examId}/approve", new ExamWorkflowRequest());
        await SendExamAsync<ExamDetailResponse>(lead, HttpMethod.Post, $"/{examId}/publish", new ExamWorkflowRequest());
        return (id, examId);
    }

    private static Task<T> SendExamAsync<T>(HttpClient client, HttpMethod method, string path, object? body)
    {
        return SendToAsync<T>(client, method, Exams + path, body);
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
        await factory.RegisterTenantAsync(tenant, AcademicRegistryAccess.ModuleKey, AssessmentAccess.ModuleKey, IntakeAccess.ModuleKey);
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
