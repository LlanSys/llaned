using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.RegularExpressions;
using LE.Application.Features.Assessment.Booklets.Contracts;
using LE.Application.Features.Grading.Contracts;
using LE.Application.Features.Intake.Contracts;
using LE.Domain.Features.Intake.Batches.Entities;
using LE.Domain.Features.Intake.Batches.Enums;
using LE.Domain.Features.Intake.Scripts.Entities;
using LE.Domain.Shared.Contracts.Common;
using LE.Infrastructure.Features.Documents;
using LE.Infrastructure.Features.Intake.Reading;
using LE.Persistence.Features.IAM.DataContext;
using LE.Persistence.Features.Intake.DataContext;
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
using LE.SharedKernel.Features.IAM.Users.Dtos;
using LE.SharedKernel.Features.Intake;
using LE.SharedKernel.Features.Intake.Batches.Dtos;
using LE.SharedKernel.Features.Intake.Exceptions.Dtos;
using LE.SharedKernel.Features.Submissions;
using LE.SharedKernel.Features.Submissions.Windows.Dtos;
using LE.Tests.Integration.Features.AcademicRegistry;
using LE.Tests.Integration.TestFixtures;
using Microsoft.AspNetCore.Hosting;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using QuestPDF.Fluent;
using QuestPDF.Infrastructure;

namespace LE.Tests.Integration.Features.Intake;

/// <summary>
/// Phase 4b end to end: student sign-in by emailed code, submission windows with late and replaced uploads, closing
/// at the deadline into a grading run with the Fake model, and what a student can and cannot reach.
/// </summary>
[Collection("Starter API")]
public sealed class StudentSubmissionApiTests(LlanEdWebApplicationFactory factory)
{
    private const string IntakeRoot = "/api/v1/intake";
    private const string StudentRoot = "/api/v1/student/windows";
    private const string Exams = "/api/v1/assessment/exams";
    private const string Lecturer = IntakeAccess.View + "," + IntakeAccess.Upload + "," + IntakeAccess.Resolve + "," + IntakeAccess.Windows + ","
        + AssessmentAccess.View + "," + AssessmentAccess.Author + "," + AssessmentAccess.Publish + "," + GradingAccess.View + "," + GradingAccess.Run;

    [Fact]
    public async Task StudentsSignInWithAnEmailedCodeAndNoAnswerRevealsWhichRegistrationNumbersExist()
    {
        var tenant = await RegisterAsync();
        var marker = Guid.CreateVersion7().ToString("N")[..10];
        var withEmail = $"jane-{marker}@example.test";
        var withdrawnEmail = $"withdrawn-{marker}@example.test";
        var (offeringId, _, students) = await SeedPublishedExamAsync(tenant, "Sign-in CAT",
            [("SIGN/001", "Jane Wanjiru", withEmail), ("SIGN/002", "No Email", null), ("SIGN/003", "Gone Student", withdrawnEmail)]);

        using var registry = Client(tenant, "registry-admin", string.Join(',', AcademicRegistryAccess.Permissions));
        (await registry.DeleteAsync($"/api/v1/academic-registry/offerings/{offeringId}/roster/students/{students["SIGN/003"]}")).EnsureSuccessStatusCode();

        // These eight sign-in calls share the TwoFactorPolicy budget (10 per 5 minutes per address) with every other
        // test in the run, which all come from the same test-server address. Give this flow its own limit so it does
        // not fail with 429 depending on what ran before it.
        using var limited = factory.WithWebHostBuilder(builder => builder.ConfigureAppConfiguration((_, configuration) =>
            configuration.AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["RateLimiting:TwoFactorPolicy:PermitLimit"] = "1000",
                ["RateLimiting:TwoFactorPolicy:QueueLimit"] = "0"
            })));

        using var anonymous = limited.CreateClient(new()
        {
            HandleCookies = false
        });

        anonymous.DefaultRequestHeaders.Add("X-Tenant-Id", tenant.ToString());
        var answers = new Dictionary<string, StudentSignInChallengeResponse>();

        foreach (var number in new[] { "SIGN/001", "SIGN/002", "SIGN/003", "NOBODY/999" })
        {
            using var response = await anonymous.PostAsJsonAsync("/api/v1/iam/auth/student/request-code", new StudentSignInCodeRequest { RegistrationNumber = number });
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            var body = await response.Content.ReadFromJsonAsync<AppResponse<StudentSignInChallengeResponse>>();
            Assert.True(body!.IsSuccess);
            answers[number] = body.Data!;
        }

        Assert.Single(answers.Values.Select(answer => answer.Message).Distinct());
        Assert.Equal(4, answers.Values.Select(answer => answer.ChallengeId).Distinct().Count());
        Assert.All(answers.Values, answer => Assert.Equal(43, answer.ChallengeId.Length));

        using var mail = factory.Services.GetRequiredService<IHttpClientFactory>().CreateClient();
        mail.BaseAddress = factory.MailpitApi;
        var code = Regex.Match(await ReadEmailAsync(mail, "Your login code", withEmail), @"<strong>(\d{6})</strong>").Groups[1].Value;
        Assert.Equal(6, code.Length);
        Assert.Equal(0, await CountEmailsAsync(mail, withdrawnEmail));

        var decoy = await VerifyAsync(anonymous, answers["NOBODY/999"].ChallengeId, code);
        var wrong = await VerifyAsync(anonymous, answers["SIGN/001"].ChallengeId, code == "000000" ? "111111" : "000000");
        Assert.False(decoy.IsSuccess);
        Assert.False(wrong.IsSuccess);
        Assert.Equal(decoy.Message, wrong.Message);

        // The general email-code endpoints refuse a student account, even with the right code, and leave the code usable.
        await using var scope = factory.Services.CreateAsyncScope();
        var accountId = await scope.ServiceProvider.GetRequiredService<IamDBContext>().Users.IgnoreQueryFilters()
            .Where(user => user.Email == withEmail).Select(user => user.Id).SingleAsync();

        using var publicSend = await anonymous.PostAsJsonAsync("/api/v1/iam/auth/email-otp/send", new SendEmailOtpRequest { UserId = accountId });
        Assert.Equal(HttpStatusCode.Unauthorized, publicSend.StatusCode);
        using var publicVerify = await anonymous.PostAsJsonAsync("/api/v1/iam/auth/email-otp/verify",
            new
            {
                UserId = accountId,
                Code = code,
                Purpose = "Login",
                FromStudentSignIn = true
            });

        Assert.Equal(HttpStatusCode.Unauthorized, publicVerify.StatusCode);

        var signedIn = await VerifyAsync(anonymous, answers["SIGN/001"].ChallengeId, code);
        Assert.True(signedIn.IsSuccess, signedIn.Message);
        Assert.Equal(withEmail, signedIn.Data!.Email);

        using var student = factory.CreateClient(new()
        {
            HandleCookies = false
        });

        student.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", signedIn.Data.Token);
        var me = (await student.GetFromJsonAsync<AppResponse<CurrentUserResponse>>("/api/v1/iam/auth/me"))!.Data!;
        Assert.Equal(new[] { SubmissionsAccess.StudentPage }, me.AvailablePages);
        Assert.Equal(new[] { SubmissionsAccess.Submit }, me.Permissions);
        Assert.Contains("Student", me.Roles);

        var windows = await student.GetFromJsonAsync<AppResponse<AcademicPage<StudentWindowResponse>>>(StudentRoot);
        Assert.True(windows!.IsSuccess);
        Assert.Equal(HttpStatusCode.Forbidden, (await student.GetAsync($"{IntakeRoot}/batches")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await student.GetAsync("/api/v1/grading/runs")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await student.GetAsync("/api/v1/iam/admin/users")).StatusCode);

        // A second request in the resend cooldown still answers the same way.
        using var again = await anonymous.PostAsJsonAsync("/api/v1/iam/auth/student/request-code", new StudentSignInCodeRequest { RegistrationNumber = "SIGN/001" });
        Assert.Equal(answers["NOBODY/999"].Message, (await again.Content.ReadFromJsonAsync<AppResponse<StudentSignInChallengeResponse>>())!.Data!.Message);
    }

    [Fact]
    public async Task UploadsAreTimedReplacedCappedAndGradedOnceTheWindowCloses()
    {
        var tenant = await RegisterAsync();
        var marker = Guid.CreateVersion7().ToString("N")[..10];
        var janeEmail = $"jane-{marker}@example.test";
        var (_, examId, students) = await SeedPublishedExamAsync(tenant, "Window CAT",
            [("WIN/001", "Jane Wanjiru", janeEmail), ("WIN/002", "Peter Otieno", null), ("WIN/003", "Late Lucy", null)]);

        using var lead = Client(tenant, TestStaff.Id(tenant, "lead-1"), Lecturer);
        var window = await OpenWindowAsync(lead, examId, DateTimeOffset.UtcNow.AddHours(-1), DateTimeOffset.UtcNow.AddHours(1), grace: 30);
        Assert.Equal("StudentSubmission", window.Summary.Source);
        Assert.Equal(3, window.Summary.ExpectedScriptCount);
        Assert.True(window.Can.ManageWindow);

        using var second = await lead.PostAsJsonAsync($"{IntakeRoot}/batches", WindowRequest(examId, DateTimeOffset.UtcNow, DateTimeOffset.UtcNow.AddHours(2), 0));
        Assert.Equal(HttpStatusCode.UnprocessableEntity, second.StatusCode);
        var staffUpload = await lead.PostAsync($"{IntakeRoot}/batches/{window.Summary.Id}/submit", null);
        Assert.Equal(HttpStatusCode.UnprocessableEntity, staffUpload.StatusCode);

        using var jane = Student(tenant, students["WIN/001"]);
        using var peter = Student(tenant, students["WIN/002"]);
        using var lucy = Student(tenant, students["WIN/003"]);
        var listed = Assert.Single((await GetAsync<AcademicPage<StudentWindowResponse>>(jane, StudentRoot)).Items);
        Assert.Equal("Open", listed.WindowStatus);
        Assert.Equal("NotSubmitted", listed.SubmissionStatus);
        Assert.True(listed.CanUpload && listed.CanDownloadBooklet);
        Assert.Equal(HttpStatusCode.NotFound, (await jane.GetAsync($"{StudentRoot}/{window.Summary.Id}/receipt")).StatusCode);

        var janeBooklet = await jane.GetByteArrayAsync($"{StudentRoot}/{window.Summary.Id}/booklet");
        var signer = factory.Services.GetRequiredService<IBookletQrSigner>();
        Assert.All(new ScriptPdfReader(new PdfiumPageReader(), new ZXingQrReader()).Read(janeBooklet, 150, 50), page => Assert.Equal(students["WIN/001"], signer.Verify(page.QrText ?? string.Empty)!.StudentId));

        var first = await UploadAsync(jane, window.Summary.Id, janeBooklet, "jane-booklet.pdf");
        Assert.Equal("Received", first.Status);
        Assert.False(first.IsLate);
        Assert.Equal(12, first.ShortChecksum.Length);
        var finalAnswers = PlainPdf("Jane's final answers");
        var replacement = await UploadAsync(jane, window.Summary.Id, finalAnswers, "jane-final.pdf");
        Assert.Equal(HttpStatusCode.UnprocessableEntity, (await PostFileAsync(jane, window.Summary.Id, finalAnswers, "again.pdf")).StatusCode);

        var janeDetail = await GetAsync<StudentWindowDetailResponse>(jane, $"{StudentRoot}/{window.Summary.Id}");
        Assert.Equal(replacement.ScriptId, janeDetail.Receipt!.ScriptId);
        Assert.Equal(new[] { "Received", "Replaced" }, janeDetail.Uploads.Select(upload => upload.Status));

        // Peter uploads Jane's booklet: the QR names another student, so the lecturer gets a QrMismatch.
        await UploadAsync(peter, window.Summary.Id, janeBooklet, "borrowed.pdf");
        Assert.Equal(HttpStatusCode.NotFound, (await peter.GetAsync($"{StudentRoot}/{Guid.CreateVersion7()}")).StatusCode);

        // The grace period: an upload after the deadline is taken and flagged late.
        await MoveWindowAsync(tenant, window.Summary.Id, DateTimeOffset.UtcNow.AddMinutes(-5));
        var late = await UploadAsync(lucy, window.Summary.Id, PlainPdf("Lucy's answers"), "lucy.pdf");
        Assert.True(late.IsLate);
        Assert.Equal("Late", Assert.Single((await GetAsync<AcademicPage<StudentWindowResponse>>(lucy, StudentRoot)).Items).WindowStatus);

        for (var upload = 2; upload <= SubmissionsAccess.MaxUploadsPerWindow; upload++)
        {
            await UploadAsync(lucy, window.Summary.Id, PlainPdf($"Lucy's answers, take {upload}"), $"lucy-{upload}.pdf");
        }

        var capped = await PostFileAsync(lucy, window.Summary.Id, PlainPdf("One too many"), "extra.pdf");
        Assert.Equal(HttpStatusCode.UnprocessableEntity, capped.StatusCode);
        Assert.Contains("all 10 uploads", await capped.Content.ReadAsStringAsync(), StringComparison.Ordinal);

        // After the grace period nothing is taken; the worker then closes the window.
        await MoveWindowAsync(tenant, window.Summary.Id, DateTimeOffset.UtcNow.AddHours(-2));
        var refused = await PostFileAsync(jane, window.Summary.Id, PlainPdf("Too late"), "too-late.pdf");
        Assert.Equal(HttpStatusCode.UnprocessableEntity, refused.StatusCode);
        Assert.Contains("deadline", await refused.Content.ReadAsStringAsync(), StringComparison.OrdinalIgnoreCase);

        await ProcessIntakeAsync(tenant);
        Assert.Equal("Accepted", (await GetAsync<StudentReceiptResponse>(jane, $"{StudentRoot}/{window.Summary.Id}/receipt")).Status);
        Assert.Equal("Problem", (await GetAsync<StudentReceiptResponse>(peter, $"{StudentRoot}/{window.Summary.Id}/receipt")).Status);
        Assert.Contains("Script received", await ReadEmailSubjectsAsync(janeEmail));

        Assert.Equal(1, await factory.Services.GetRequiredService<ISubmissionWindowCloser>().CloseTenantAsync(tenant, CancellationToken.None));
        var closed = await SendToAsync<BatchDetailResponse>(lead, HttpMethod.Get, $"{IntakeRoot}/batches/{window.Summary.Id}", null);
        Assert.Equal("NeedsAttention", closed.Summary.Status);
        Assert.Contains(closed.Scripts, script => script.Status == "Superseded");
        Assert.True(Assert.Single(closed.Scripts, script => script.Id == late.ScriptId).IsLate);

        // The lecturer excludes the borrowed booklet; the batch becomes ready and grading starts on its own.
        var mismatch = Assert.Single((await SendToAsync<AcademicPage<ExceptionQueueItemResponse>>(lead, HttpMethod.Get,
            $"{IntakeRoot}/batches/{window.Summary.Id}/exceptions?status=Open", null)).Items);

        Assert.Equal("QrMismatch", mismatch.Exception.Kind);
        await SendToAsync<object>(lead, HttpMethod.Post, $"{IntakeRoot}/exceptions/{mismatch.Exception.Id}/resolve",
            new ResolveExceptionRequest { Action = "Dismiss", Note = "Not this student's booklet." });

        var run = Assert.Single((await SendToAsync<AcademicPage<GradingRunSummaryResponse>>(lead, HttpMethod.Get, "/api/v1/grading/runs", null)).Items);
        Assert.Equal("BatchReady", run.Trigger);
        Assert.Equal(2, run.TotalScripts);
        await GradeAsync(tenant);
        var graded = await SendToAsync<GradingRunDetailResponse>(lead, HttpMethod.Get, $"/api/v1/grading/runs/{run.Id}", null);
        Assert.Equal(2, graded.Scripts.Count);
        Assert.Equal(new[] { false, true }, graded.Scripts.OrderBy(script => script.RegistrationNumber).Select(script => script.IsLate));
        Assert.Equal("Closed", Assert.Single((await GetAsync<AcademicPage<StudentWindowResponse>>(jane, StudentRoot)).Items).WindowStatus);
    }

    [Fact]
    public async Task EmptyWindowsCloseWithoutGradingAndOnlyWindowManagersMoveDeadlines()
    {
        var tenant = await RegisterAsync();
        var (_, examId, _) = await SeedPublishedExamAsync(tenant, "Empty CAT", [("EMP/001", "Only Student", null)]);
        using var lead = Client(tenant, TestStaff.Id(tenant, "lead-1"), Lecturer);
        using var uploader = Client(tenant, TestStaff.Id(tenant, "lead-1"), IntakeAccess.View + "," + IntakeAccess.Upload);

        Assert.Equal(HttpStatusCode.Forbidden, (await uploader.PostAsJsonAsync($"{IntakeRoot}/batches",
            WindowRequest(examId, DateTimeOffset.UtcNow, DateTimeOffset.UtcNow.AddHours(1), 0))).StatusCode);

        var first = await OpenWindowAsync(lead, examId, DateTimeOffset.UtcNow, DateTimeOffset.UtcNow.AddHours(1), grace: 0);
        var due = DateTimeOffset.UtcNow.AddHours(3);
        Assert.Equal(HttpStatusCode.Forbidden, (await uploader.PostAsJsonAsync($"{IntakeRoot}/batches/{first.Summary.Id}/window/extend",
            new ExtendWindowRequest { DueAt = due, GraceMinutes = 10 })).StatusCode);

        var extended = await SendToAsync<BatchDetailResponse>(lead, HttpMethod.Post, $"{IntakeRoot}/batches/{first.Summary.Id}/window/extend",
            new ExtendWindowRequest { DueAt = due, GraceMinutes = 10 });

        Assert.Equal(10, extended.Summary.GraceMinutes);
        Assert.Equal(due.ToUnixTimeSeconds(), extended.Summary.DueAt!.Value.ToUnixTimeSeconds());

        var closedNow = await SendToAsync<BatchDetailResponse>(lead, HttpMethod.Post, $"{IntakeRoot}/batches/{first.Summary.Id}/window/close", null);
        Assert.Equal("Closed", closedNow.Summary.Status);

        var second = await OpenWindowAsync(lead, examId, DateTimeOffset.UtcNow, DateTimeOffset.UtcNow.AddHours(1), grace: 5);
        await MoveWindowAsync(tenant, second.Summary.Id, DateTimeOffset.UtcNow.AddMinutes(-3));
        var closer = factory.Services.GetRequiredService<ISubmissionWindowCloser>();
        Assert.Equal(0, await closer.CloseTenantAsync(tenant, CancellationToken.None));
        await MoveWindowAsync(tenant, second.Summary.Id, DateTimeOffset.UtcNow.AddMinutes(-6));
        Assert.Equal(1, await closer.CloseTenantAsync(tenant, CancellationToken.None));
        Assert.Equal("Closed", (await SendToAsync<BatchDetailResponse>(lead, HttpMethod.Get, $"{IntakeRoot}/batches/{second.Summary.Id}", null)).Summary.Status);
        Assert.Empty((await SendToAsync<AcademicPage<GradingRunSummaryResponse>>(lead, HttpMethod.Get, "/api/v1/grading/runs", null)).Items);
    }

    /// <summary>A student can go back to a file they replaced; only their current upload counts as a duplicate.</summary>
    [Fact]
    public async Task AStudentCanGoBackToAFileTheyReplaced()
    {
        var tenant = await RegisterAsync();
        var (_, examId, students) = await SeedPublishedExamAsync(tenant, "Revert CAT", [("REV/001", "Changed Mind", null)]);
        using var lead = Client(tenant, TestStaff.Id(tenant, "lead-1"), Lecturer);
        var window = await OpenWindowAsync(lead, examId, DateTimeOffset.UtcNow.AddMinutes(-5), DateTimeOffset.UtcNow.AddHours(1), grace: 0);
        using var student = Student(tenant, students["REV/001"]);
        var original = PlainPdf("First answers");

        // Made once: a generated PDF holds its creation time, so making it again can give a different file.
        var replacement = PlainPdf("Second thoughts");

        await UploadAsync(student, window.Summary.Id, original, "first.pdf");
        await UploadAsync(student, window.Summary.Id, replacement, "second.pdf");
        Assert.Equal(HttpStatusCode.UnprocessableEntity, (await PostFileAsync(student, window.Summary.Id, replacement, "same.pdf")).StatusCode);

        var reverted = await UploadAsync(student, window.Summary.Id, original, "first-again.pdf");
        var detail = await GetAsync<StudentWindowDetailResponse>(student, $"{StudentRoot}/{window.Summary.Id}");

        Assert.Equal(reverted.ScriptId, detail.Receipt!.ScriptId);
        Assert.Equal(new[] { "Received", "Replaced", "Replaced" }, detail.Uploads.Select(upload => upload.Status));
    }

    /// <summary>
    /// Two uploads from one student can land at the same moment (a double click, two devices) and both stay active.
    /// Closing the window keeps only the newest, so one script per student is graded.
    /// </summary>
    [Fact]
    public async Task ClosingAWindowKeepsOnlyEachStudentsNewestUpload()
    {
        var tenant = await RegisterAsync();
        var (_, examId, students) = await SeedPublishedExamAsync(tenant, "Race CAT", [("RACE/001", "Double Clicker", null)]);
        using var lead = Client(tenant, TestStaff.Id(tenant, "lead-1"), Lecturer);
        var window = await OpenWindowAsync(lead, examId, DateTimeOffset.UtcNow.AddMinutes(-5), DateTimeOffset.UtcNow.AddHours(1), grace: 0);
        var studentId = students["RACE/001"];
        var now = DateTimeOffset.UtcNow;
        var older = Script.CreateStudentUpload(window.Summary.Id, "first-click.pdf", $"intake/{Guid.CreateVersion7():N}/original.pdf", new string('A', 64),
            1024, 1, studentId, false, "student-race", now.AddSeconds(-1));

        var newer = Script.CreateStudentUpload(window.Summary.Id, "second-click.pdf", $"intake/{Guid.CreateVersion7():N}/original.pdf", new string('B', 64),
            1024, 1, studentId, false, "student-race", now);

        using (var scope = factory.Services.CreateScope())
        {
            scope.ServiceProvider.GetRequiredService<IWorkspaceTenantOverride>().TenantId = tenant;
            var db = scope.ServiceProvider.GetRequiredService<IntakeDBContext>();
            db.Scripts.AddRange(older, newer);
            await db.SaveChangesAsync();
        }

        var closed = await SendToAsync<BatchDetailResponse>(lead, HttpMethod.Post, $"{IntakeRoot}/batches/{window.Summary.Id}/window/close", null);

        Assert.Equal("Superseded", Assert.Single(closed.Scripts, script => script.Id == older.Id).Status);
        Assert.NotEqual("Superseded", Assert.Single(closed.Scripts, script => script.Id == newer.Id).Status);
    }

    /// <summary>Every window is reachable: open ones by deadline, then the closed ones, with none dropped past 200.</summary>
    [Fact]
    public async Task TheWindowListIsPagedWithOpenWindowsBeforeClosedOnes()
    {
        const int open = 203;
        var tenant = await RegisterAsync();
        var (offeringId, examId, students) = await SeedPublishedExamAsync(tenant, "Paged CAT", [("PAGE/001", "Busy Student", null)]);
        var now = DateTimeOffset.UtcNow;

        IntakeBatch Window(DateTimeOffset dueAt, int grace)
        {
            return IntakeBatch.CreateWindow(examId, offeringId, Guid.CreateVersion7(), 1, PaperKind.Booklet, 1, dueAt.AddDays(-2), dueAt, grace, "lead-1", dueAt.AddDays(-2));
        }

        var upcoming = Enumerable.Range(1, open).Select(hour => Window(now.AddHours(hour), 0)).ToList();
        var inGrace = Window(now.AddMinutes(-30), 60);
        var closed = new[] { Window(now.AddDays(-3), 0), Window(now.AddDays(-1), 0) };

        using (var scope = factory.Services.CreateScope())
        {
            scope.ServiceProvider.GetRequiredService<IWorkspaceTenantOverride>().TenantId = tenant;
            var db = scope.ServiceProvider.GetRequiredService<IntakeDBContext>();
            db.IntakeBatches.AddRange([.. closed, inGrace, .. upcoming]);
            await db.SaveChangesAsync();
        }

        using var student = Student(tenant, students["PAGE/001"]);
        var first = await GetAsync<AcademicPage<StudentWindowResponse>>(student, StudentRoot);
        Assert.Equal(open + 3, first.TotalRecords);
        Assert.Equal(ListPaging.DefaultPageSize, first.Items.Count);
        Assert.Equal("Late", first.Items[0].WindowStatus);

        var seen = new List<StudentWindowResponse>();

        for (var page = 1; page <= 3; page++)
        {
            seen.AddRange((await GetAsync<AcademicPage<StudentWindowResponse>>(student, $"{StudentRoot}?page={page}&pageSize=100")).Items);
        }

        Assert.Equal(new[] { inGrace.Id }.Concat(upcoming.Select(window => window.Id)).Concat(closed.Select(window => window.Id)), seen.Select(window => window.Id));
        Assert.All(seen.TakeLast(2), window => Assert.Equal("Closed", window.WindowStatus));

        var pastTheEnd = await GetAsync<AcademicPage<StudentWindowResponse>>(student, $"{StudentRoot}?page=99&pageSize=100");
        Assert.Equal(3, pastTheEnd.Page);
    }

    [Fact]
    public async Task StudentsReachOnlyTheirOwnWindowsInTheirOwnWorkspace()
    {
        var tenant = await RegisterAsync();
        var (offeringId, examId, students) = await SeedPublishedExamAsync(tenant, "Isolation CAT",
            [("ISO/001", "Enrolled Student", null), ("ISO/002", "Withdrawn Student", null)]);

        using var registry = Client(tenant, "registry-admin", string.Join(',', AcademicRegistryAccess.Permissions));
        (await registry.DeleteAsync($"/api/v1/academic-registry/offerings/{offeringId}/roster/students/{students["ISO/002"]}")).EnsureSuccessStatusCode();

        using var lead = Client(tenant, TestStaff.Id(tenant, "lead-1"), Lecturer);
        var window = await OpenWindowAsync(lead, examId, DateTimeOffset.UtcNow.AddMinutes(-5), DateTimeOffset.UtcNow.AddHours(1), grace: 0);
        var path = $"{StudentRoot}/{window.Summary.Id}";

        using var enrolled = Student(tenant, students["ISO/001"]);
        await UploadAsync(enrolled, window.Summary.Id, PlainPdf("Enrolled answers"), "answers.pdf");

        using var withdrawn = Student(tenant, students["ISO/002"]);
        Assert.Empty((await GetAsync<AcademicPage<StudentWindowResponse>>(withdrawn, StudentRoot)).Items);
        Assert.Equal(HttpStatusCode.NotFound, (await withdrawn.GetAsync(path)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await withdrawn.GetAsync(path + "/receipt")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await withdrawn.GetAsync(path + "/booklet")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await PostFileAsync(withdrawn, window.Summary.Id, PlainPdf("Sneaky"), "sneaky.pdf")).StatusCode);

        // A staff account holding the permission but no student claim is refused; students cannot reach staff routes.
        using var staff = Client(tenant, TestStaff.Id(tenant, "lead-1"), SubmissionsAccess.Submit + "," + Lecturer);
        Assert.Equal(HttpStatusCode.Forbidden, (await staff.GetAsync(StudentRoot)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await enrolled.GetAsync($"{IntakeRoot}/batches/{window.Summary.Id}")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await enrolled.GetAsync($"{Exams}/{examId}/booklets")).StatusCode);

        // The same student id presented in another workspace sees nothing.
        var other = await RegisterAsync();
        using var elsewhere = Student(other, students["ISO/001"]);
        Assert.Empty((await GetAsync<AcademicPage<StudentWindowResponse>>(elsewhere, StudentRoot)).Items);
        Assert.Equal(HttpStatusCode.NotFound, (await elsewhere.GetAsync(path)).StatusCode);

        var unentitled = Guid.CreateVersion7();
        await factory.RegisterTenantAsync(unentitled, AcademicRegistryAccess.ModuleKey, AssessmentAccess.ModuleKey, IntakeAccess.ModuleKey);
        using var outsider = Student(unentitled, students["ISO/001"]);
        Assert.Equal(HttpStatusCode.Forbidden, (await outsider.GetAsync(StudentRoot)).StatusCode);
    }

    private static CreateBatchRequest WindowRequest(Guid examId, DateTimeOffset opensAt, DateTimeOffset dueAt, int grace)
    {
        return new CreateBatchRequest { ExamId = examId, Source = "StudentSubmission", PaperKind = "Booklet", OpensAt = opensAt, DueAt = dueAt, GraceMinutes = grace };
    }

    private static Task<BatchDetailResponse> OpenWindowAsync(HttpClient lead, Guid examId, DateTimeOffset opensAt, DateTimeOffset dueAt, int grace)
    {
        return SendToAsync<BatchDetailResponse>(lead, HttpMethod.Post, $"{IntakeRoot}/batches", WindowRequest(examId, opensAt, dueAt, grace));
    }

    /// <summary>Moves a window's deadline in the database, standing in for the clock moving on.</summary>
    private async Task MoveWindowAsync(Guid tenant, Guid batchId, DateTimeOffset dueAt)
    {
        using var scope = factory.Services.CreateScope();
        scope.ServiceProvider.GetRequiredService<IWorkspaceTenantOverride>().TenantId = tenant;
        var db = scope.ServiceProvider.GetRequiredService<IntakeDBContext>();
        var opensAt = dueAt.AddHours(-3);
        await db.IntakeBatches.Where(batch => batch.Id == batchId)
            .ExecuteUpdateAsync(setters => setters.SetProperty(batch => batch.DueAt, dueAt).SetProperty(batch => batch.OpensAt, opensAt));
    }

    private static async Task<StudentReceiptResponse> UploadAsync(HttpClient student, Guid windowId, byte[] pdf, string name)
    {
        using var response = await PostFileAsync(student, windowId, pdf, name);
        var text = await response.Content.ReadAsStringAsync();
        Assert.True(response.IsSuccessStatusCode, $"upload: {(int)response.StatusCode} {text}");
        return JsonSerializer.Deserialize<AppResponse<StudentReceiptResponse>>(text, new JsonSerializerOptions(JsonSerializerDefaults.Web))!.Data!;
    }

    private static async Task<HttpResponseMessage> PostFileAsync(HttpClient student, Guid windowId, byte[] pdf, string name)
    {
        using var form = new MultipartFormDataContent();
        using var file = new ByteArrayContent(pdf);
        file.Headers.ContentType = new MediaTypeHeaderValue("application/pdf");
        form.Add(file, "File", name);
        return await student.PostAsync($"{StudentRoot}/{windowId}/script", form);
    }

    private static async Task<AppResponse<LoginResponse>> VerifyAsync(HttpClient client, string challenge, string code)
    {
        using var response = await client.PostAsJsonAsync("/api/v1/iam/auth/student/verify-code",
            new VerifyStudentSignInCodeRequest { ChallengeId = challenge, Code = code, DeviceFingerprint = "integration" });

        return (await response.Content.ReadFromJsonAsync<AppResponse<LoginResponse>>())!;
    }

    private async Task ProcessIntakeAsync(Guid tenant)
    {
        var processor = factory.Services.GetRequiredService<IIntakeScriptProcessor>();

        for (var pass = 0; pass < 20; pass++)
        {
            if (await processor.ProcessTenantAsync(tenant, CancellationToken.None) == 0)
            {
                return;
            }
        }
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

    private async Task<(Guid OfferingId, Guid ExamId, IReadOnlyDictionary<string, Guid> Students)> SeedPublishedExamAsync(
        Guid tenant,
        string title,
        IReadOnlyList<(string RegistrationNumber, string FullName, string? Email)> roster)
    {
        await factory.CreateStaffAsync(tenant, "lead-1", "moderator-1");
        using var registry = Client(tenant, "registry-admin", string.Join(',', AcademicRegistryAccess.Permissions));
        var offering = await AcademicRegistryApiTests.CreateOfferingAsync(registry);
        var id = offering.Offering.Id;
        await AcademicRegistryApiTests.PostAsync<OfferingDetailResponse>(registry, $"/offerings/{id}/lecturers",
            new AssignLecturerRequest { UserId = TestStaff.Id(tenant, "lead-1"), Role = "Lead" });

        await AcademicRegistryApiTests.PostAsync<OfferingDetailResponse>(registry, $"/offerings/{id}/lecturers",
            new AssignLecturerRequest { UserId = TestStaff.Id(tenant, "moderator-1"), Role = "Moderator" });

        var students = new Dictionary<string, Guid>();

        foreach (var (number, name, email) in roster)
        {
            var entry = await AcademicRegistryApiTests.PostAsync<RosterEntryResponse>(registry, $"/offerings/{id}/roster/students",
                new EnrollStudentRequest { RegistrationNumber = number, FullName = name, Email = email });

            students[number] = entry.StudentId;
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
            Stem = "Compare stacks and queues.",
            MaxMarks = 10
        });

        var questions = exam.Sections.SelectMany(section => section.Questions).ToList();
        await SendToAsync<ExamDetailResponse>(lead, HttpMethod.Put, $"{Exams}/{examId}/scheme", new SchemeRequest
        {
            Answers =
            [
                new SchemeAnswerRequest { QuestionId = questions.Single(item => item.Number == "1").Id, CorrectOptions = ["A"] },
                new SchemeAnswerRequest { QuestionId = questions.Single(item => item.Number == "2").Id, ModelAnswer = "Stacks are LIFO; queues are FIFO." }
            ],
            Criteria =
            [
                new RubricCriterionRequest { QuestionId = questions.Single(item => item.Number == "2").Id, Description = "Explains both", MaxMarks = 10 }
            ]
        });

        await SendToAsync<ExamDetailResponse>(lead, HttpMethod.Post, $"{Exams}/{examId}/submit", new ExamWorkflowRequest());
        await SendToAsync<ExamDetailResponse>(moderator, HttpMethod.Post, $"{Exams}/{examId}/approve", new ExamWorkflowRequest());
        await SendToAsync<ExamDetailResponse>(lead, HttpMethod.Post, $"{Exams}/{examId}/publish", new ExamWorkflowRequest());
        return (id, examId, students);
    }

    private static byte[] PlainPdf(string text)
    {
        QuestPDF.Settings.License = LicenseType.Community;
        return Document.Create(container => container.Page(page => page.Content().Text(text))).GeneratePdf();
    }

    private static async Task<T> GetAsync<T>(HttpClient client, string path)
    {
        return await SendToAsync<T>(client, HttpMethod.Get, path, null);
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
        var payload = JsonSerializer.Deserialize<AppResponse<T>>(text, new JsonSerializerOptions(JsonSerializerDefaults.Web));
        return payload!.Data!;
    }

    private async Task<IReadOnlyList<string>> ReadEmailSubjectsAsync(string email)
    {
        using var mail = factory.Services.GetRequiredService<IHttpClientFactory>().CreateClient();
        mail.BaseAddress = factory.MailpitApi;
        using var summary = await mail.GetFromJsonAsync<JsonDocument>("/api/v1/messages?limit=500");
        return summary!.RootElement.GetProperty("messages").EnumerateArray()
            .Where(message => message.GetProperty("To").EnumerateArray().Any(recipient => recipient.GetProperty("Address").GetString() == email))
            .Select(message => message.GetProperty("Subject").GetString() ?? string.Empty).ToList();
    }

    private static async Task<int> CountEmailsAsync(HttpClient client, string email)
    {
        using var summary = await client.GetFromJsonAsync<JsonDocument>("/api/v1/messages?limit=500");
        return summary!.RootElement.GetProperty("messages").EnumerateArray()
            .Count(message => message.GetProperty("To").EnumerateArray().Any(recipient => recipient.GetProperty("Address").GetString() == email));
    }

    private static async Task<string> ReadEmailAsync(HttpClient client, string subject, string email)
    {
        using var summary = await client.GetFromJsonAsync<JsonDocument>("/api/v1/messages?limit=500");
        var message = summary!.RootElement.GetProperty("messages").EnumerateArray().First(message =>
            message.GetProperty("Subject").GetString() == subject && message.GetProperty("To").EnumerateArray()
                .Any(recipient => recipient.GetProperty("Address").GetString() == email));

        using var content = await client.GetFromJsonAsync<JsonDocument>("/api/v1/message/" + message.GetProperty("ID").GetString());
        return content!.RootElement.GetProperty("HTML").GetString()!;
    }

    private async Task<Guid> RegisterAsync()
    {
        var tenant = Guid.CreateVersion7();
        await factory.RegisterTenantAsync(tenant, AcademicRegistryAccess.ModuleKey, AssessmentAccess.ModuleKey, IntakeAccess.ModuleKey, GradingAccess.ModuleKey,
            SubmissionsAccess.ModuleKey);

        return tenant;
    }

    private HttpClient Student(Guid tenant, Guid studentId)
    {
        var client = Client(tenant, $"student-{studentId:N}", SubmissionsAccess.Submit);
        client.DefaultRequestHeaders.Add("X-Test-StudentId", studentId.ToString());
        return client;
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
