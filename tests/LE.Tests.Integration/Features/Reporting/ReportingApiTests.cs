using System.IO.Compression;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using DocumentFormat.OpenXml.Packaging;
using DocumentFormat.OpenXml.Spreadsheet;
using LE.Domain.Features.Review.Batches.Entities;
using LE.Domain.Features.Review.Batches.Enums;
using LE.Domain.Features.Review.Scripts.Entities;
using LE.Domain.Features.Review.Scripts.Enums;
using LE.Domain.Shared.Contracts.Common;
using LE.Persistence.Features.Review.DataContext;
using LE.SharedKernel.Dtos.Common;
using LE.SharedKernel.Features.AcademicRegistry;
using LE.SharedKernel.Features.AcademicRegistry.Offerings.Dtos;
using LE.SharedKernel.Features.AcademicRegistry.Rosters.Dtos;
using LE.SharedKernel.Features.Assessment;
using LE.SharedKernel.Features.Assessment.Exams.Dtos;
using LE.SharedKernel.Features.Assessment.Questions.Dtos;
using LE.SharedKernel.Features.Assessment.Schemes.Dtos;
using LE.SharedKernel.Features.Assessment.Sections.Dtos;
using LE.SharedKernel.Features.Reporting;
using LE.SharedKernel.Features.Reporting.Marksheets.Dtos;
using LE.SharedKernel.Features.Reporting.Reports.Dtos;
using LE.SharedKernel.Features.Reporting.Settings.Dtos;
using LE.SharedKernel.Features.Review;
using LE.Tests.Integration.Features.AcademicRegistry;
using LE.Tests.Integration.TestFixtures;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using UglyToad.PdfPig;

namespace LE.Tests.Integration.Features.Reporting;

/// <summary>Marksheets end to end: only final marks count, issued copies never change, and the offering's row-level rule holds.</summary>
[Collection("Starter API")]
public sealed class ReportingApiTests(LlanEdWebApplicationFactory factory)
{
    private const string Root = "/api/v1/reporting";
    private const string Exams = "/api/v1/assessment/exams";
    private const string Authoring = AssessmentAccess.View + "," + AssessmentAccess.Author + "," + AssessmentAccess.Publish;
    private const string Issuing = ReportingAccess.View + "," + ReportingAccess.Issue;
    private const string Everything = Issuing + "," + ReportingAccess.ManageAll + "," + ReportingAccess.Settings;

    private static readonly (string Number, string Name)[] Students =
        [("CSC/2026/101", "Amina Otieno"), ("CSC/2026/102", "Brian Mwangi"), ("CSC/2026/103", "=HYPERLINK(1)")];

    [Fact]
    public async Task OnlyFinalMarksCountAndIssuedCopiesNeverChange()
    {
        var tenant = await RegisterAsync(ReportingAccess.ModuleKey);
        var course = await SeedCourseAsync(tenant);
        await SeedMarksAsync(tenant, course);
        using var lead = Client(tenant, TestStaff.Id(tenant, "lead-1"), Issuing);
        var path = $"/marksheets/{course.OfferingId}";

        // Marks still in moderation are nobody's result.
        var draft = await SendAsync<MarksheetResponse>(lead, HttpMethod.Get, path, null);
        Assert.Equal(3, draft.Rows.Count);
        Assert.All(draft.Rows, row => Assert.Equal(("Missing", null, null), (row.Status, row.Total, row.Grade)));
        await AssertStatusAsync(HttpStatusCode.UnprocessableEntity, lead, HttpMethod.Post, path + "/issue", new IssueMarksheetRequest { Fingerprint = draft.Fingerprint });

        // A missing main exam is missing, not zero.
        await SetStatusAsync(tenant, BatchReviewStatus.Final);
        var final = await SendAsync<MarksheetResponse>(lead, HttpMethod.Get, path, null);
        Assert.Equal((65, "B", "Pass"), (final.Rows[0].Total, final.Rows[0].Grade, final.Rows[0].Status));
        Assert.Equal((20m, 45m), (final.Rows[0].Cat, final.Rows[0].Exam));
        Assert.Equal((null, null, "Missing"), (final.Rows[1].Total, final.Rows[1].Grade, final.Rows[1].Status));
        Assert.Equal((30, "E", "Fail"), (final.Rows[2].Total, final.Rows[2].Grade, final.Rows[2].Status));

        // The file for the university system needs an issued sheet, and nobody issues marks they have not seen.
        await AssertStatusAsync(HttpStatusCode.UnprocessableEntity, lead, HttpMethod.Get, path + "/files/csv", null);
        await AssertStatusAsync(HttpStatusCode.Conflict, lead, HttpMethod.Post, path + "/issue", new IssueMarksheetRequest { Fingerprint = draft.Fingerprint });
        var request = new IssueMarksheetRequest { Fingerprint = final.Fingerprint };
        var issued = await SendAsync<MarksheetResponse>(lead, HttpMethod.Post, path + "/issue", request);
        Assert.Equal(1, Assert.Single(issued.Issued).Version);
        Assert.False(issued.IsOutOfDate);
        await AssertStatusAsync(HttpStatusCode.UnprocessableEntity, lead, HttpMethod.Post, path + "/issue", request);
        var csv = await lead.GetByteArrayAsync(Root + path + "/files/csv?issue=1");

        // Reopening a batch withdraws its marks from the draft at once and leaves the issued copy alone.
        await SetStatusAsync(tenant, BatchReviewStatus.Reviewing);
        var reopened = await SendAsync<MarksheetResponse>(lead, HttpMethod.Get, path, null);
        Assert.True(reopened.IsOutOfDate);
        Assert.All(reopened.Rows, row => Assert.Null(row.Total));
        Assert.Equal(csv, await lead.GetByteArrayAsync(Root + path + "/files/csv?issue=1"));

        // The same marks again are not out of date, and a corrected sheet is the next version.
        await SetStatusAsync(tenant, BatchReviewStatus.Released);
        Assert.False((await SendAsync<MarksheetResponse>(lead, HttpMethod.Get, path, null)).IsOutOfDate);
        var without = await SendAsync<MarksheetResponse>(lead, HttpMethod.Put, $"{path}/exams/{course.CatId}", new SetExamIncludedRequest { Included = false });
        Assert.True(without.IsOutOfDate);
        Assert.False(without.Exams.Single(exam => exam.ExamId == course.CatId).Included);
        var restored = await SendAsync<MarksheetResponse>(lead, HttpMethod.Put, $"{path}/exams/{course.CatId}", new SetExamIncludedRequest { Included = true });
        Assert.Equal(final.Fingerprint, restored.Fingerprint);

        using var officer = Client(tenant, "officer-1", Everything);
        await SendAsync<ReportingSettingsResponse>(officer, HttpMethod.Put, "/settings/weights", new SaveWeightingRequest { Scope = "Workspace", CatPercent = 40 });
        var reweighted = await SendAsync<MarksheetResponse>(officer, HttpMethod.Get, path, null);
        Assert.Equal((40, true), (reweighted.CatPercent, reweighted.IsOutOfDate));
        var second = await SendAsync<MarksheetResponse>(officer, HttpMethod.Post, path + "/issue", new IssueMarksheetRequest { Fingerprint = reweighted.Fingerprint });
        Assert.Equal([2, 1], second.Issued.Select(item => item.Version));
        Assert.Equal(csv, await lead.GetByteArrayAsync(Root + path + "/files/csv?issue=1"));
        Assert.Equal(2, Assert.Single(await SendAsync<IReadOnlyList<MarksheetSummaryResponse>>(lead, HttpMethod.Get, "/marksheets", null)).IssuedVersion);
    }

    [Fact]
    public async Task FilesShowTheSameMarksAsTheScreenAndRunNothing()
    {
        var tenant = await RegisterAsync(ReportingAccess.ModuleKey);
        var course = await SeedCourseAsync(tenant);
        await SeedMarksAsync(tenant, course);
        await SetStatusAsync(tenant, BatchReviewStatus.Final);
        using var lead = Client(tenant, TestStaff.Id(tenant, "lead-1"), Issuing);
        var path = $"/marksheets/{course.OfferingId}";
        var files = Root + path + "/files/";

        var draftText = PdfText(await lead.GetByteArrayAsync(files + "pdf"));
        Assert.Contains("DRAFT", draftText, StringComparison.Ordinal);

        var draft = await SendAsync<MarksheetResponse>(lead, HttpMethod.Get, path, null);
        await SendAsync<MarksheetResponse>(lead, HttpMethod.Post, path + "/issue", new IssueMarksheetRequest { Fingerprint = draft.Fingerprint });

        var text = PdfText(await lead.GetByteArrayAsync(files + "pdf?issue=1"));
        Assert.DoesNotContain("DRAFT", text, StringComparison.Ordinal);

        foreach (var expected in new[] { "CSC 301", "CSC/2026/101", "Amina Otieno", "65", "Version 1", "Department Chair", "External Examiner", "Page 1 of" })
        {
            Assert.Contains(expected, text, StringComparison.Ordinal);
        }

        var lines = Encoding.UTF8.GetString(await lead.GetByteArrayAsync(files + "csv?issue=1")).Split("\r\n", StringSplitOptions.RemoveEmptyEntries);
        Assert.Equal(
            [
                "RegistrationNumber,FullName,CourseCode,Term,Group,Cat,Exam,Total,Grade,Status",
                "CSC/2026/101,Amina Otieno,CSC 301,2026/27 Semester 1,A,20,45,65,B,Pass",
                "CSC/2026/102,Brian Mwangi,CSC 301,2026/27 Semester 1,A,15,,,,Missing",
                "CSC/2026/103,'=HYPERLINK(1),CSC 301,2026/27 Semester 1,A,10,20,30,E,Fail"
            ],
            lines);

        using var stream = new MemoryStream(await lead.GetByteArrayAsync(files + "xlsx?issue=1"));
        using var workbook = SpreadsheetDocument.Open(stream, isEditable: false);
        Assert.Empty(new DocumentFormat.OpenXml.Validation.OpenXmlValidator().Validate(workbook));
        var sheet = workbook.WorkbookPart!.Workbook!.Descendants<Sheet>().Single(item => item.Name == "Marks");
        var rows = ((WorksheetPart)workbook.WorkbookPart.GetPartById(sheet.Id!)).Worksheet!.Descendants<Row>().ToList();
        Assert.Equal(["CSC/2026/101", "Amina Otieno", "20", "45", "", "65", "B", "Pass", ""], rows[1].Elements<Cell>().Select(cell => cell.InnerText));
        var name = rows[3].Elements<Cell>().ElementAt(1);
        Assert.Equal((CellValues.InlineString, "=HYPERLINK(1)"), (name.DataType!.Value, name.InnerText));
        Assert.Empty(rows.SelectMany(row => row.Descendants<CellFormula>()));

        Assert.Equal(HttpStatusCode.NotFound, (await lead.GetAsync(files + "pdf?issue=9")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await lead.GetAsync(files + "exe")).StatusCode);
    }

    [Fact]
    public async Task SettingsChangeGradesAndRejectBadScalesAndStaleSaves()
    {
        var tenant = await RegisterAsync(ReportingAccess.ModuleKey);
        var course = await SeedCourseAsync(tenant);
        await SeedMarksAsync(tenant, course);
        await SetStatusAsync(tenant, BatchReviewStatus.Final);
        using var officer = Client(tenant, "officer-1", Everything);
        var path = $"/marksheets/{course.OfferingId}";

        var settings = await SendAsync<ReportingSettingsResponse>(officer, HttpMethod.Get, "/settings", null);
        Assert.Equal((30, 4, null), (settings.CatPercent, settings.Scales.Count, settings.RowVersion));
        Assert.Single(settings.Courses);

        // An offering's weight wins over its course's, which wins over the workspace's.
        await SendAsync<ReportingSettingsResponse>(officer, HttpMethod.Put, "/settings/weights",
            new SaveWeightingRequest { Scope = "Course", TargetId = settings.Courses[0].Id, CatPercent = 50 });

        Assert.Equal(50, (await SendAsync<MarksheetResponse>(officer, HttpMethod.Get, path, null)).CatPercent);
        settings = await SendAsync<ReportingSettingsResponse>(officer, HttpMethod.Put, "/settings/weights",
            new SaveWeightingRequest { Scope = "Offering", TargetId = course.OfferingId, CatPercent = 0 });

        var examOnly = await SendAsync<MarksheetResponse>(officer, HttpMethod.Get, path, null);
        Assert.Equal((0, "Offering"), (examOnly.CatPercent, examOnly.WeightSource));
        Assert.Equal(64, examOnly.Rows[0].Total);

        foreach (var weighting in settings.Weightings)
        {
            settings = await SendAsync<ReportingSettingsResponse>(officer, HttpMethod.Delete, $"/settings/weights/{weighting.Id}", null);
        }

        Assert.Equal(30, (await SendAsync<MarksheetResponse>(officer, HttpMethod.Get, path, null)).CatPercent);

        // Students with no programme are graded on the degree scale.
        var scale = new SaveGradeScaleRequest
        {
            Scope = "Level",
            TargetKey = "Degree",
            PassMark = 50,
            Bands = [new() { Grade = "Good", MinMark = 50 }, new() { Grade = "Poor", MinMark = 0 }]
        };

        settings = await SendAsync<ReportingSettingsResponse>(officer, HttpMethod.Put, "/settings/scales", scale);
        Assert.Equal("Good", (await SendAsync<MarksheetResponse>(officer, HttpMethod.Get, path, null)).Rows[0].Grade);

        // Saving again without the version just made is a lost update.
        await AssertStatusAsync(HttpStatusCode.Conflict, officer, HttpMethod.Put, "/settings/scales", scale);
        scale.RowVersion = settings.Scales.Single(item => item.TargetKey == "Degree").RowVersion;
        scale.Bands = [new() { Grade = "Good", MinMark = 50 }, new() { Grade = "Poor", MinMark = 10 }];
        await AssertStatusAsync(HttpStatusCode.UnprocessableEntity, officer, HttpMethod.Put, "/settings/scales", scale);
        await AssertStatusAsync(HttpStatusCode.UnprocessableEntity, officer, HttpMethod.Put, "/settings/scales",
            new SaveGradeScaleRequest { Scope = "Programme", TargetKey = Guid.CreateVersion7().ToString(), PassMark = 40, Bands = scale.Bands });

        await AssertStatusAsync(HttpStatusCode.UnprocessableEntity, officer, HttpMethod.Put, "/settings/weights",
            new SaveWeightingRequest { Scope = "Course", TargetId = Guid.CreateVersion7(), CatPercent = 10 });
    }

    [Fact]
    public async Task OnlyTheCoursesOwnStaffReachItsMarksheet()
    {
        var tenant = await RegisterAsync(ReportingAccess.ModuleKey);
        var course = await SeedCourseAsync(tenant);
        await SeedMarksAsync(tenant, course);
        await SetStatusAsync(tenant, BatchReviewStatus.Final);
        var path = $"/marksheets/{course.OfferingId}";
        var include = new SetExamIncludedRequest { Included = false };
        var issue = new IssueMarksheetRequest { Fingerprint = "anything" };

        using var stranger = Client(tenant, "stranger", Issuing);
        using var outsider = Client(await RegisterAsync(ReportingAccess.ModuleKey), TestStaff.Id(tenant, "lead-1"), Everything);

        foreach (var hidden in new[] { stranger, outsider })
        {
            Assert.Empty(await SendAsync<IReadOnlyList<MarksheetSummaryResponse>>(hidden, HttpMethod.Get, "/marksheets", null));
            await AssertStatusAsync(HttpStatusCode.NotFound, hidden, HttpMethod.Get, path, null);
            await AssertStatusAsync(HttpStatusCode.NotFound, hidden, HttpMethod.Get, path + "/files/pdf", null);
            await AssertStatusAsync(HttpStatusCode.NotFound, hidden, HttpMethod.Post, path + "/issue", issue);
            await AssertStatusAsync(HttpStatusCode.NotFound, hidden, HttpMethod.Put, $"{path}/exams/{course.CatId}", include);
        }

        // A moderator sees the sheet; only the lead issues it, and only with the permission.
        using var moderator = Client(tenant, TestStaff.Id(tenant, "moderator-1"), Issuing);
        Assert.False((await SendAsync<MarksheetResponse>(moderator, HttpMethod.Get, path, null)).CanIssue);
        await AssertStatusAsync(HttpStatusCode.Forbidden, moderator, HttpMethod.Post, path + "/issue", issue);
        await AssertStatusAsync(HttpStatusCode.Forbidden, moderator, HttpMethod.Put, $"{path}/exams/{course.CatId}", include);
        using var viewer = Client(tenant, TestStaff.Id(tenant, "lead-1"), ReportingAccess.View);
        await AssertStatusAsync(HttpStatusCode.Forbidden, viewer, HttpMethod.Post, path + "/issue", issue);
        using var issuerWithoutView = Client(tenant, TestStaff.Id(tenant, "lead-1"), ReportingAccess.Issue);
        await AssertStatusAsync(HttpStatusCode.Forbidden, issuerWithoutView, HttpMethod.Post, path + "/issue", issue);

        using var lead = Client(tenant, TestStaff.Id(tenant, "lead-1"), Issuing);
        await AssertStatusAsync(HttpStatusCode.Forbidden, lead, HttpMethod.Get, "/settings", null);
        await AssertStatusAsync(HttpStatusCode.Forbidden, lead, HttpMethod.Put, "/settings/weights", new SaveWeightingRequest { Scope = "Workspace", CatPercent = 10 });

        using var unentitled = Client(await RegisterAsync(), TestStaff.Id(tenant, "lead-1"), Everything);
        await AssertStatusAsync(HttpStatusCode.Forbidden, unentitled, HttpMethod.Get, "/marksheets", null);
    }

    [Fact]
    public async Task WiderReportsUseIssuedResultsAndOnlyExamsOfficersRunThem()
    {
        var tenant = await RegisterAsync(ReportingAccess.ModuleKey);
        var course = await SeedCourseAsync(tenant);
        await SeedMarksAsync(tenant, course);
        await SetStatusAsync(tenant, BatchReviewStatus.Final);
        using var lead = Client(tenant, TestStaff.Id(tenant, "lead-1"), Issuing);
        using var officer = Client(tenant, "officer-1", Everything);

        var choices = await SendAsync<ReportChoicesResponse>(officer, HttpMethod.Get, "/reports/choices", null);
        var consolidated = $"/reports/consolidated/{Assert.Single(choices.Programmes).Id}/{Assert.Single(choices.Terms).Id}";
        var student = Assert.Single(await SendAsync<IReadOnlyList<ReportStudentResponse>>(officer, HttpMethod.Get, "/reports/students?search=otieno", null));
        Assert.Equal(("CSC/2026/101", "BSc Computer Science"), (student.RegistrationNumber, student.ProgrammeName));
        Assert.Empty(await SendAsync<IReadOnlyList<ReportStudentResponse>>(officer, HttpMethod.Get, "/reports/students?search=%25%25", null));
        Assert.Empty(await SendAsync<IReadOnlyList<ReportStudentResponse>>(officer, HttpMethod.Get, "/reports/students?search=o", null));
        var transcript = $"/reports/transcripts/{student.Id}";
        var zip = $"/marksheets/files/csv?offering={course.OfferingId}";

        // Draft results are in none of them.
        await AssertStatusAsync(HttpStatusCode.UnprocessableEntity, officer, HttpMethod.Get, consolidated + "/pdf", null);
        await AssertStatusAsync(HttpStatusCode.UnprocessableEntity, officer, HttpMethod.Get, transcript, null);
        await AssertStatusAsync(HttpStatusCode.NotFound, officer, HttpMethod.Get, zip, null);
        await AssertStatusAsync(HttpStatusCode.UnprocessableEntity, officer, HttpMethod.Get, "/marksheets/files/csv", null);

        var draft = await SendAsync<MarksheetResponse>(lead, HttpMethod.Get, $"/marksheets/{course.OfferingId}", null);
        Assert.Equal((2, 1, 47.5m, 50m), (draft.Distribution.WithResult, draft.Distribution.WithoutResult, draft.Distribution.Mean, draft.Distribution.PassRate));
        await SendAsync<MarksheetResponse>(lead, HttpMethod.Post, $"/marksheets/{course.OfferingId}/issue", new IssueMarksheetRequest { Fingerprint = draft.Fingerprint });

        // Later changes wait for the next issue.
        await SetStatusAsync(tenant, BatchReviewStatus.Reviewing);

        var sheet = PdfText(await officer.GetByteArrayAsync(Root + consolidated + "/pdf"));

        foreach (var expected in new[] { "CONSOLIDATED MARKSHEET", "BSc Computer Science", "CSC 301", "Amina Otieno", "65 B", "Missing", "Department Chair" })
        {
            Assert.Contains(expected, sheet, StringComparison.Ordinal);
        }

        using (var workbook = SpreadsheetDocument.Open(new MemoryStream(await officer.GetByteArrayAsync(Root + consolidated + "/xlsx")), isEditable: false))
        {
            Assert.Empty(new DocumentFormat.OpenXml.Validation.OpenXmlValidator().Validate(workbook));
        }

        var full = PdfText(await officer.GetByteArrayAsync(Root + transcript));
        Assert.Contains("CSC 301 Algorithms 65 B Pass", full, StringComparison.Ordinal);
        Assert.DoesNotContain("Brian", full, StringComparison.Ordinal);
        Assert.Contains("CSC 301 Algorithms B Pass", PdfText(await officer.GetByteArrayAsync(Root + transcript + "?gradesOnly=true")), StringComparison.Ordinal);

        using (var archive = new ZipArchive(new MemoryStream(await lead.GetByteArrayAsync(Root + zip))))
        {
            var entry = Assert.Single(archive.Entries);
            Assert.Equal("CSC-301-2026-27-Semester-1-A-v1.csv", entry.FullName);
        }

        // A lecturer sees no reports across courses, and another workspace finds nothing.
        Assert.False((await SendAsync<ReportChoicesResponse>(lead, HttpMethod.Get, "/reports/choices", null)).CanReport);

        foreach (var path in new[] { consolidated + "/pdf", transcript, "/reports/students?search=otieno" })
        {
            await AssertStatusAsync(HttpStatusCode.Forbidden, lead, HttpMethod.Get, path, null);
        }

        using var stranger = Client(tenant, "stranger", Issuing);
        await AssertStatusAsync(HttpStatusCode.NotFound, stranger, HttpMethod.Get, zip, null);
        using var outsider = Client(await RegisterAsync(ReportingAccess.ModuleKey), "officer-1", Everything);

        foreach (var path in new[] { consolidated + "/pdf", transcript, zip })
        {
            await AssertStatusAsync(HttpStatusCode.NotFound, outsider, HttpMethod.Get, path, null);
        }

        Assert.Empty(await SendAsync<IReadOnlyList<ReportStudentResponse>>(outsider, HttpMethod.Get, "/reports/students?search=otieno", null));
    }

    private static string PdfText(byte[] content)
    {
        using var document = PdfDocument.Open(content);
        return string.Join('\n', document.GetPages().Select(page => string.Join(' ', page.GetWords().Select(word => word.Text))));
    }

    /// <summary>CAT marks out of 30 for everyone and exam marks out of 70 for all but the second student, still in moderation.</summary>
    private Task SeedMarksAsync(Guid tenant, SeededCourse course)
    {
        return WithReviewsAsync(tenant, async db =>
        {
            AddBatch(db, course, course.CatId, 30m, [20m, 15m, 10m]);
            AddBatch(db, course, course.ExamId, 70m, [45m, null, 20m]);
            await db.SaveChangesAsync();
        });
    }

    private static void AddBatch(ReviewDBContext db, SeededCourse course, Guid examId, decimal maxMarks, decimal?[] marks)
    {
        var batch = BatchReview.Create(Guid.CreateVersion7(), examId, course.OfferingId, 1);
        db.BatchReviews.Add(batch).Property(item => item.Status).CurrentValue = BatchReviewStatus.InModeration;

        for (var index = 0; index < marks.Length; index++)
        {
            if (marks[index] is { } mark)
            {
                var script = ScriptReview.Create(batch.Id,
                    new ScriptReviewSource(Guid.CreateVersion7(), course.StudentIds[index], Students[index].Number, 1, null, 1, maxMarks, []));

                var entry = db.ScriptReviews.Add(script);
                entry.Property(item => item.Status).CurrentValue = ScriptReviewStatus.Approved;
                entry.Property(item => item.TotalMarks).CurrentValue = mark;
                entry.Property(item => item.MaxMarks).CurrentValue = maxMarks;
            }
        }
    }

    private Task SetStatusAsync(Guid tenant, BatchReviewStatus status)
    {
        return WithReviewsAsync(tenant, async db =>
        {
            foreach (var batch in await db.BatchReviews.ToListAsync())
            {
                db.Entry(batch).Property(item => item.Status).CurrentValue = status;
            }

            await db.SaveChangesAsync();
        });
    }

    private async Task WithReviewsAsync(Guid tenant, Func<ReviewDBContext, Task> action)
    {
        using var scope = factory.Services.CreateScope();
        var connection = scope.ServiceProvider.GetRequiredService<ReviewDBContext>().Database.GetConnectionString();
        var options = new DbContextOptionsBuilder<ReviewDBContext>().UseNpgsql(connection).Options;
        await using var db = new ReviewDBContext(options, TimeProvider.System, new TestTenantProvider { TenantId = tenant }, new TestActorProvider());
        await action(db);
    }

    private async Task<SeededCourse> SeedCourseAsync(Guid tenant)
    {
        await factory.CreateStaffAsync(tenant, "lead-1", "moderator-1");
        using var registry = Client(tenant, "registry-admin", string.Join(',', AcademicRegistryAccess.Permissions));
        var id = (await AcademicRegistryApiTests.CreateOfferingAsync(registry)).Offering.Id;

        foreach (var (user, role) in new[] { ("lead-1", "Lead"), ("moderator-1", "Moderator") })
        {
            await AcademicRegistryApiTests.PostAsync<OfferingDetailResponse>(registry, $"/offerings/{id}/lecturers",
                new AssignLecturerRequest { UserId = TestStaff.Id(tenant, user), Role = role });
        }

        var students = new List<Guid>();

        foreach (var (number, name) in Students)
        {
            var entry = await AcademicRegistryApiTests.PostAsync<RosterEntryResponse>(registry, $"/offerings/{id}/roster/students",
                new EnrollStudentRequest { RegistrationNumber = number, FullName = name, ProgrammeCode = "BSC-CS" });

            students.Add(entry.StudentId);
        }

        return new SeededCourse(id, await PublishExamAsync(tenant, id, "CAT 1", "Cat"), await PublishExamAsync(tenant, id, "Main Exam", "MainExam"), students);
    }

    private async Task<Guid> PublishExamAsync(Guid tenant, Guid offeringId, string title, string kind)
    {
        using var lead = Client(tenant, TestStaff.Id(tenant, "lead-1"), Authoring);
        using var moderator = Client(tenant, TestStaff.Id(tenant, "moderator-1"), AssessmentAccess.View + "," + AssessmentAccess.Moderate);
        var exam = await SendToAsync<ExamDetailResponse>(lead, HttpMethod.Post, Exams,
            new ExamRequest { CourseOfferingId = offeringId, Title = title, Kind = kind, DurationMinutes = 60 });

        var path = $"{Exams}/{exam.Summary.Id}";
        exam = await SendToAsync<ExamDetailResponse>(lead, HttpMethod.Post, path + "/sections", new SectionRequest { Title = "Section A", Order = 1 });
        exam = await SendToAsync<ExamDetailResponse>(lead, HttpMethod.Post, $"{path}/sections/{exam.Sections.Single().Id}/questions", new QuestionRequest
        {
            Number = "1",
            Order = 1,
            Type = "Mcq",
            Stem = "Which structure is LIFO?",
            MaxMarks = 2,
            Options = ["Stack", "Queue"]
        });

        await SendToAsync<ExamDetailResponse>(lead, HttpMethod.Put, path + "/scheme", new SchemeRequest
        {
            Answers = [new SchemeAnswerRequest { QuestionId = exam.Sections.Single().Questions.Single().Id, CorrectOptions = ["A"] }]
        });

        await SendToAsync<ExamDetailResponse>(lead, HttpMethod.Post, path + "/submit", new ExamWorkflowRequest());
        await SendToAsync<ExamDetailResponse>(moderator, HttpMethod.Post, path + "/approve", new ExamWorkflowRequest());
        await SendToAsync<ExamDetailResponse>(lead, HttpMethod.Post, path + "/publish", new ExamWorkflowRequest());
        return exam.Summary.Id;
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
        return (await response.Content.ReadFromJsonAsync<AppResponse<T>>())!.Data!;
    }

    private static async Task AssertStatusAsync(HttpStatusCode expected, HttpClient client, HttpMethod method, string path, object? body)
    {
        using var request = new HttpRequestMessage(method, Root + path);

        if (body is not null)
        {
            request.Content = JsonContent.Create(body, body.GetType());
        }

        var response = await client.SendAsync(request);
        Assert.True(response.StatusCode == expected, $"{method} {path}: {(int)response.StatusCode} {await response.Content.ReadAsStringAsync()}");
    }

    private async Task<Guid> RegisterAsync(params string[] modules)
    {
        var tenant = Guid.CreateVersion7();
        await factory.RegisterTenantAsync(tenant, [AcademicRegistryAccess.ModuleKey, AssessmentAccess.ModuleKey, ReviewAccess.ModuleKey, .. modules]);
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

    private sealed record SeededCourse(Guid OfferingId, Guid CatId, Guid ExamId, IReadOnlyList<Guid> StudentIds);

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
