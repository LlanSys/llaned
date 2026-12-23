using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using LE.SharedKernel.Dtos.Common;
using LE.SharedKernel.Features.AcademicRegistry;
using LE.SharedKernel.Features.AcademicRegistry.Common.Dtos;
using LE.SharedKernel.Features.AcademicRegistry.Offerings.Dtos;
using LE.SharedKernel.Features.AcademicRegistry.Rosters.Dtos;
using LE.SharedKernel.Features.AcademicRegistry.Structure.Dtos;
using LE.SharedKernel.Features.Assessment;
using LE.SharedKernel.Features.Assessment.Exams.Dtos;
using LE.SharedKernel.Features.Assessment.Questions.Dtos;
using LE.SharedKernel.Features.Assessment.Schemes.Dtos;
using LE.SharedKernel.Features.Assessment.Sections.Dtos;
using LE.Tests.Integration.Features.AcademicRegistry;
using LE.Tests.Integration.TestFixtures;

namespace LE.Tests.Integration.Features.Assessment;

[Collection("Starter API")]
public sealed class AssessmentApiTests(LlanEdWebApplicationFactory factory)
{
    private const string Root = "/api/v1/assessment/exams";
    private const string Lecturer = AssessmentAccess.View + "," + AssessmentAccess.Author + "," + AssessmentAccess.Publish;
    private const string Moderator = AssessmentAccess.View + "," + AssessmentAccess.Moderate;
    private static readonly string Everything = string.Join(',', AssessmentAccess.Permissions);

    [Fact]
    public async Task LeadModeratorAndHeadOfDepartmentCompleteTheWorkflowAndPublishedExamsAreLocked()
    {
        var tenant = await RegisterAsync();
        var offeringId = await SeedOfferingAsync(tenant);
        using var lead = Client(tenant, TestStaff.Id(tenant, "lead-1"), Lecturer);
        using var moderator = Client(tenant, TestStaff.Id(tenant, "moderator-1"), Moderator);
        using var hod = Client(tenant, TestStaff.Id(tenant, "hod-1"), Moderator);

        var exam = await NewExamAsync(lead, offeringId);
        Assert.Equal("Draft", exam.Summary.Status);
        Assert.Equal(12, exam.Summary.TotalMarks);
        Assert.True(exam.Can.Author);

        Assert.Equal(HttpStatusCode.Forbidden, (await Workflow(moderator, exam, "submit")).StatusCode);
        (await Workflow(lead, exam, "submit")).EnsureSuccessStatusCode();
        Assert.Equal(HttpStatusCode.Forbidden, (await Workflow(lead, exam, "approve")).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await Workflow(moderator, exam, "request-changes", " ")).StatusCode);

        var returned = await SendAsync<ExamDetailResponse>(moderator, HttpMethod.Post, $"/{Id(exam)}/request-changes",
            new ExamWorkflowRequest { Comment = "Clarify question 2." });

        Assert.Equal("ChangesRequested", returned.Summary.Status);
        (await Workflow(lead, exam, "submit", "Clarified.")).EnsureSuccessStatusCode();
        var approved = await SendAsync<ExamDetailResponse>(hod, HttpMethod.Post, $"/{Id(exam)}/approve", new ExamWorkflowRequest());
        Assert.Equal("Approved", approved.Summary.Status);

        Assert.Equal(HttpStatusCode.Forbidden, (await Workflow(moderator, exam, "publish")).StatusCode);
        var published = await SendAsync<ExamDetailResponse>(lead, HttpMethod.Post, $"/{Id(exam)}/publish", new ExamWorkflowRequest());
        Assert.Equal("Published", published.Summary.Status);
        Assert.Equal("Active", published.CurrentScheme!.Status);
        Assert.Equal(5, published.Log.Count);

        var section = published.Sections.Single();
        var edit = await lead.PostAsJsonAsync($"{Root}/{Id(exam)}/sections/{section.Id}/questions", Essay("3"));
        Assert.Equal(HttpStatusCode.UnprocessableEntity, edit.StatusCode);
        Assert.Equal(HttpStatusCode.UnprocessableEntity,
            (await lead.PutAsJsonAsync($"{Root}/{Id(exam)}/scheme", Scheme(published, "A"))).StatusCode);

        var mine = (await SendAsync<AcademicPage<ExamSummaryResponse>>(moderator, HttpMethod.Get, "?status=Published", null)).Items;
        Assert.Equal(Id(exam), Assert.Single(mine).Id);
        Assert.Empty((await SendAsync<AcademicPage<ExamSummaryResponse>>(moderator, HttpMethod.Get, "?status=Draft", null)).Items);
    }

    [Fact]
    public async Task PublishedSchemesAreRevisedWithAReasonAndKeepTheirHistory()
    {
        var tenant = await RegisterAsync();
        var offeringId = await SeedOfferingAsync(tenant);
        using var lead = Client(tenant, TestStaff.Id(tenant, "lead-1"), Lecturer);
        using var officer = Client(tenant, "exams-officer", Everything);
        var exam = await NewExamAsync(lead, offeringId);

        (await Workflow(lead, exam, "submit")).EnsureSuccessStatusCode();
        (await Workflow(officer, exam, "approve")).EnsureSuccessStatusCode();
        var published = await SendAsync<ExamDetailResponse>(officer, HttpMethod.Post, $"/{Id(exam)}/publish", new ExamWorkflowRequest());

        var blank = await lead.PostAsJsonAsync($"{Root}/{Id(exam)}/scheme/revisions",
            new ReviseSchemeRequest { Reason = " ", Scheme = Scheme(published, "B") });

        Assert.Equal(HttpStatusCode.BadRequest, blank.StatusCode);
        var revised = await SendAsync<ExamDetailResponse>(lead, HttpMethod.Post, $"/{Id(exam)}/scheme/revisions",
            new ReviseSchemeRequest { Reason = "Option B is the correct key.", Scheme = Scheme(published, "B") });

        Assert.Equal(2, revised.CurrentScheme!.Version);
        var history = await SendAsync<IReadOnlyList<SchemeResponse>>(lead, HttpMethod.Get, $"/{Id(exam)}/scheme/history", null);
        Assert.Equal(2, history.Count);
        Assert.Contains(history, item => item.Version == 1 && item.Status == "Superseded");
        Assert.Contains(history, item => item.Version == 2 && item.Status == "Active" && item.Reason == "Option B is the correct key.");
    }

    [Fact]
    public async Task BookletsDownloadAsPdfForTheOfferingLecturers()
    {
        var tenant = await RegisterAsync();
        var offeringId = await SeedOfferingAsync(tenant);
        using var lead = Client(tenant, TestStaff.Id(tenant, "lead-1"), Lecturer);
        using var moderator = Client(tenant, TestStaff.Id(tenant, "moderator-1"), Moderator + "," + AssessmentAccess.Author);
        var exam = await NewExamAsync(lead, offeringId);

        Assert.Equal(HttpStatusCode.UnprocessableEntity, (await lead.GetAsync($"{Root}/{Id(exam)}/booklets")).StatusCode);
        (await Workflow(lead, exam, "submit")).EnsureSuccessStatusCode();
        (await Workflow(moderator, exam, "approve")).EnsureSuccessStatusCode();

        var response = await lead.GetAsync($"{Root}/{Id(exam)}/booklets");
        var text = await response.Content.ReadAsStringAsync();
        Assert.True(response.IsSuccessStatusCode, text);
        Assert.Equal("application/pdf", response.Content.Headers.ContentType?.MediaType);
        var bytes = await response.Content.ReadAsByteArrayAsync();
        Assert.Equal("%PDF"u8.ToArray(), bytes[..4]);
        Assert.Equal(HttpStatusCode.Forbidden, (await moderator.GetAsync($"{Root}/{Id(exam)}/booklets")).StatusCode);
    }

    [Fact]
    public async Task ExamListPagesOnlyTheExamsTheUserCanSee()
    {
        var tenant = await RegisterAsync();
        var offeringId = await SeedOfferingAsync(tenant);
        using var lead = Client(tenant, TestStaff.Id(tenant, "lead-1"), Lecturer);
        using var stranger = Client(tenant, TestStaff.Id(tenant, "stranger"), Lecturer);
        var older = await NewExamAsync(lead, offeringId);
        var newer = await NewExamAsync(lead, offeringId);

        var first = await SendAsync<AcademicPage<ExamSummaryResponse>>(lead, HttpMethod.Get, "?page=1&pageSize=1", null);
        var second = await SendAsync<AcademicPage<ExamSummaryResponse>>(lead, HttpMethod.Get, "?page=2&pageSize=1", null);
        var beyond = await SendAsync<AcademicPage<ExamSummaryResponse>>(lead, HttpMethod.Get, "?page=9&pageSize=1", null);

        Assert.Equal(Id(newer), Assert.Single(first.Items).Id);
        Assert.Equal(Id(older), Assert.Single(second.Items).Id);
        Assert.Equal((2, 2, Id(older)), (beyond.TotalRecords, beyond.Page, Assert.Single(beyond.Items).Id));
        Assert.Equal(0, (await SendAsync<AcademicPage<ExamSummaryResponse>>(stranger, HttpMethod.Get, "?page=1&pageSize=1", null)).TotalRecords);
    }

    [Fact]
    public async Task UnassignedUsersAndOtherTenantsCannotReachExams()
    {
        var tenant = await RegisterAsync();
        var offeringId = await SeedOfferingAsync(tenant);
        using var lead = Client(tenant, TestStaff.Id(tenant, "lead-1"), Lecturer);
        using var stranger = Client(tenant, "stranger", Lecturer + "," + AssessmentAccess.Moderate);
        var exam = await NewExamAsync(lead, offeringId);

        Assert.Equal(HttpStatusCode.Forbidden, (await stranger.PostAsJsonAsync(Root, NewExam(offeringId))).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await stranger.GetAsync($"{Root}/{Id(exam)}")).StatusCode);
        Assert.Empty((await SendAsync<AcademicPage<ExamSummaryResponse>>(stranger, HttpMethod.Get, string.Empty, null)).Items);

        using var viewer = Client(tenant, TestStaff.Id(tenant, "lead-1"), AssessmentAccess.View);
        Assert.Equal(HttpStatusCode.Forbidden, (await viewer.PostAsJsonAsync(Root, NewExam(offeringId))).StatusCode);

        var other = await RegisterAsync();
        using var outsider = Client(other, TestStaff.Id(tenant, "lead-1"), Everything);
        Assert.Equal(HttpStatusCode.NotFound, (await outsider.GetAsync($"{Root}/{Id(exam)}")).StatusCode);
        Assert.Empty((await SendAsync<AcademicPage<ExamSummaryResponse>>(outsider, HttpMethod.Get, string.Empty, null)).Items);

        var withoutModule = Guid.CreateVersion7();
        await factory.RegisterTenantAsync(withoutModule, AcademicRegistryAccess.ModuleKey);
        using var unentitled = Client(withoutModule, TestStaff.Id(tenant, "lead-1"), Everything);
        Assert.Equal(HttpStatusCode.Forbidden, (await unentitled.GetAsync(Root)).StatusCode);
    }

    private async Task<ExamDetailResponse> NewExamAsync(HttpClient lead, Guid offeringId)
    {
        var exam = await SendAsync<ExamDetailResponse>(lead, HttpMethod.Post, string.Empty, NewExam(offeringId));
        exam = await SendAsync<ExamDetailResponse>(lead, HttpMethod.Post, $"/{Id(exam)}/sections", new SectionRequest { Title = "Section A", Order = 1 });
        var sectionId = exam.Sections.Single().Id;
        await SendAsync<ExamDetailResponse>(lead, HttpMethod.Post, $"/{Id(exam)}/sections/{sectionId}/questions", new QuestionRequest
        {
            Number = "1",
            Order = 1,
            Type = "Mcq",
            Stem = "Which structure is LIFO?",
            MaxMarks = 2,
            Options = ["Stack", "Queue", "Heap"]
        });

        exam = await SendAsync<ExamDetailResponse>(lead, HttpMethod.Post, $"/{Id(exam)}/sections/{sectionId}/questions", Essay("2"));
        return await SendAsync<ExamDetailResponse>(lead, HttpMethod.Put, $"/{Id(exam)}/scheme", Scheme(exam, "A"));
    }

    private static SchemeRequest Scheme(ExamDetailResponse exam, string key)
    {
        var questions = exam.Sections.SelectMany(section => section.Questions).ToList();
        var mcq = questions.Single(question => question.Number == "1").Id;
        var essay = questions.Single(question => question.Number == "2").Id;
        return new SchemeRequest
        {
            Answers =
            [
                new SchemeAnswerRequest { QuestionId = mcq, CorrectOptions = [key] },
                new SchemeAnswerRequest { QuestionId = essay, ModelAnswer = "A balanced argument with evidence." }
            ],
            Criteria =
            [
                new RubricCriterionRequest { QuestionId = essay, Description = "Argument", MaxMarks = 6 },
                new RubricCriterionRequest { QuestionId = essay, Description = "Evidence", MaxMarks = 4 }
            ]
        };
    }

    private static QuestionRequest Essay(string number)
    {
        return new QuestionRequest { Number = number, Order = 2, Type = "Essay", Stem = "Compare stacks and queues.", MaxMarks = 10 };
    }

    private static ExamRequest NewExam(Guid offeringId)
    {
        return new ExamRequest { CourseOfferingId = offeringId, Title = "CAT 1", Kind = "Cat", DurationMinutes = 60 };
    }

    private static Guid Id(ExamDetailResponse exam)
    {
        return exam.Summary.Id;
    }

    private static Task<HttpResponseMessage> Workflow(HttpClient client, ExamDetailResponse exam, string action, string? comment = null)
    {
        return client.PostAsJsonAsync($"{Root}/{Id(exam)}/{action}", new ExamWorkflowRequest { Comment = comment });
    }

    private static async Task<T> SendAsync<T>(HttpClient client, HttpMethod method, string path, object? body)
    {
        using var request = new HttpRequestMessage(method, Root + path);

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

    private async Task<Guid> SeedOfferingAsync(Guid tenant)
    {
        await factory.CreateStaffAsync(tenant, "lead-1", "moderator-1", "hod-1");
        using var registry = Client(tenant, "registry-admin", string.Join(',', AcademicRegistryAccess.Permissions));
        var offering = await AcademicRegistryApiTests.CreateOfferingAsync(registry);
        var id = offering.Offering.Id;
        var department = (await AcademicRegistryApiTests.GetAsync<AcademicPage<DepartmentResponse>>(registry, "/departments")).Items.Single();
        (await registry.PutAsJsonAsync("/api/v1/academic-registry/departments/" + department.Id, new DepartmentRequest
        {
            FacultyId = department.FacultyId,
            Code = department.Code,
            Name = department.Name,
            HeadOfDepartmentUserId = TestStaff.Id(tenant, "hod-1")
        })).EnsureSuccessStatusCode();

        await AcademicRegistryApiTests.PostAsync<OfferingDetailResponse>(registry, $"/offerings/{id}/lecturers",
            new AssignLecturerRequest { UserId = TestStaff.Id(tenant, "lead-1"), Role = "Lead" });

        await AcademicRegistryApiTests.PostAsync<OfferingDetailResponse>(registry, $"/offerings/{id}/lecturers",
            new AssignLecturerRequest { UserId = TestStaff.Id(tenant, "moderator-1"), Role = "Moderator" });

        await AcademicRegistryApiTests.PostAsync<RosterEntryResponse>(registry, $"/offerings/{id}/roster/students",
            new EnrollStudentRequest { RegistrationNumber = "CSC/2026/001", FullName = "Jane Wanjiru" });

        return id;
    }

    private async Task<Guid> RegisterAsync()
    {
        var tenant = Guid.CreateVersion7();
        await factory.RegisterTenantAsync(tenant, AcademicRegistryAccess.ModuleKey, AssessmentAccess.ModuleKey);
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
