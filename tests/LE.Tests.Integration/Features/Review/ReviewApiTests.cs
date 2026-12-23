using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using LE.Application.Features.Assessment.Booklets.Contracts;
using LE.Application.Features.Grading.Contracts;
using LE.Application.Features.Intake.Contracts;
using LE.Infrastructure.Features.Documents;
using LE.Infrastructure.Features.Intake.Reading;
using LE.Persistence.Features.Review.DataContext;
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
using LE.SharedKernel.Features.Review;
using LE.SharedKernel.Features.Review.Batches.Dtos;
using LE.SharedKernel.Features.Review.Common.Dtos;
using LE.SharedKernel.Features.Review.Scripts.Dtos;
using LE.SharedKernel.Features.Submissions;
using LE.SharedKernel.Features.Submissions.Marks.Dtos;
using LE.Tests.Integration.Features.AcademicRegistry;
using LE.Tests.Integration.TestFixtures;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using UglyToad.PdfPig.Writer;

namespace LE.Tests.Integration.Features.Review;

/// <summary>
/// Review end to end after a Fake-model grading run: marking, approval, moderation by someone who took no part, release
/// to students and reopening, behind the offering's row-level rule.
/// </summary>
[Collection("Starter API")]
public sealed partial class ReviewApiTests(LlanEdWebApplicationFactory factory)
{
    private const string Root = "/api/v1/review";
    private const string Marks = "/api/v1/student/marks";
    private const string IntakeRoot = "/api/v1/intake";
    private const string Exams = "/api/v1/assessment/exams";
    private const string Everything = ReviewAccess.View + "," + ReviewAccess.Mark + "," + ReviewAccess.Moderate + "," + ReviewAccess.Release + "," + ReviewAccess.ManageAll;
    private const string Moderating = ReviewAccess.View + "," + ReviewAccess.Moderate;
    private const string Lecturer = IntakeAccess.View + "," + IntakeAccess.Upload + "," + IntakeAccess.Resolve + "," + AssessmentAccess.View + ","
        + AssessmentAccess.Author + "," + AssessmentAccess.Publish + "," + GradingAccess.View + "," + GradingAccess.Run + "," + ReviewAccess.View + ","
        + ReviewAccess.Mark + "," + ReviewAccess.Release;

    private static readonly string[] Students = ["CSC/2026/101", "CSC/2026/102", "CSC/2026/103"];

    private readonly Dictionary<string, Guid> _studentIds = [];

    [Fact]
    public async Task MarksGoFromGradingThroughModerationToTheStudentAndBack()
    {
        var tenant = await RegisterAsync();
        var (_, _, batchId) = await ReadyBatchAsync(tenant, "CAT 1", "Compare stacks and queues.", scripts: 2);
        await GradeAllAsync(tenant);
        using var lead = Client(tenant, TestStaff.Id(tenant, "lead-1"), Lecturer);
        using var moderator = Client(tenant, TestStaff.Id(tenant, "moderator-1"), Moderating);
        using var student = Student(tenant, Students[0]);
        using var otherStudent = Student(tenant, Students[1]);

        // The grading run opened the review.
        var listed = Assert.Single(await SendAsync<IReadOnlyList<ReviewBatchSummaryResponse>>(lead, HttpMethod.Get, "/batches", null));
        Assert.Equal(("Reviewing", 2, 0), (listed.Status, listed.Scripts, listed.Approved));
        Assert.Equal(("StaffUpload", new DateOnly(2026, 12, 1), "Hall B"), (listed.Source, listed.SittingDate, listed.Venue));
        var batch = await BatchAsync(lead, batchId);
        Assert.Equal((listed.SittingDate, listed.Venue), (batch.Summary.SittingDate, batch.Summary.Venue));
        Assert.Equal(listed.Id, batch.Summary.Id);

        // Marks have limits and changing the suggestion needs a reason.
        var script = await ScriptAsync(lead, batch, Students[0]);
        Assert.Equal((12m, 12m, 2), (script.TotalMarks, script.MaxMarks, script.Answers.Count));
        var essay = AnswerPath(script, "2");
        await AssertStatusAsync(HttpStatusCode.UnprocessableEntity, lead, HttpMethod.Put, essay, new SaveAnswerRequest { Mark = 7m, RowVersion = script.RowVersion });
        await AssertStatusAsync(HttpStatusCode.UnprocessableEntity, lead, HttpMethod.Put, essay,
            new SaveAnswerRequest { Mark = 10.5m, InternalReason = "Too generous", RowVersion = script.RowVersion });

        var saved = await SaveAsync(lead, script, "2", 7.255m, "SECRET-REASON", "Compare them in more depth.");
        Assert.Equal(9.26m, saved.TotalMarks);
        Assert.Equal("Overridden", saved.Answers.Single(answer => answer.Label == "2").Decision);
        Assert.Equal(10m, saved.Answers.Single(answer => answer.Label == "2").SuggestedMark);

        // Saving from an old page is refused, even for a different answer.
        await AssertStatusAsync(HttpStatusCode.Conflict, lead, HttpMethod.Put, AnswerPath(script, "1"), new SaveAnswerRequest { Mark = 2m, RowVersion = script.RowVersion });
        await AssertStatusAsync(HttpStatusCode.Conflict, lead, HttpMethod.Post, $"/scripts/{script.Id}/approve", new ReviewChangeRequest { RowVersion = script.RowVersion });

        // The edited script is left for a person; the other one is approved in bulk.
        await AssertStatusAsync(HttpStatusCode.UnprocessableEntity, lead, HttpMethod.Post, $"/batches/{listed.Id}/submit", new ReviewChangeRequest { RowVersion = batch.RowVersion });
        var bulk = await SendAsync<BulkApproveResponse>(lead, HttpMethod.Post, $"/batches/{listed.Id}/approve-unflagged", null);
        Assert.Equal(1, bulk.Approved);
        Assert.Equal((Students[0], "Already edited"), (Assert.Single(bulk.Skipped).RegistrationNumber, bulk.Skipped[0].Reason));
        saved = await ScriptActionAsync(lead, saved, "approve");
        Assert.Equal("Approved", saved.Status);
        await AssertStatusAsync(HttpStatusCode.UnprocessableEntity, lead, HttpMethod.Put, essay, new SaveAnswerRequest { Mark = 10m, RowVersion = saved.RowVersion });

        batch = await BatchActionAsync(lead, await BatchAsync(lead, listed.Id), "submit");
        Assert.Equal("InModeration", batch.Summary.Status);
        Assert.Equal(2, batch.Sample.Count);

        // Locked: no marks change, and the marker cannot moderate whatever permissions they hold.
        using var markerWithEverything = Client(tenant, TestStaff.Id(tenant, "lead-1").ToUpperInvariant(), Everything);
        var locked = await ScriptAsync(lead, batch, Students[0]);
        Assert.True(locked.IsLocked);
        await AssertStatusAsync(HttpStatusCode.UnprocessableEntity, lead, HttpMethod.Put, essay,
            new SaveAnswerRequest { Mark = 1m, InternalReason = "Late change", RowVersion = locked.RowVersion });

        foreach (var action in new[] { "approve", "reopen", "use-new-grade" })
        {
            await AssertStatusAsync(HttpStatusCode.UnprocessableEntity, lead, HttpMethod.Post, $"/scripts/{locked.Id}/{action}",
                new ReviewChangeRequest { RowVersion = locked.RowVersion });
        }

        Assert.Equal(0, (await SendAsync<BulkApproveResponse>(lead, HttpMethod.Post, $"/batches/{listed.Id}/approve-unflagged", null)).Approved);
        await AssertMarkerCannotModerateAsync(markerWithEverything, batch);
        Assert.True((await BatchAsync(markerWithEverything, listed.Id)).Permissions.HelpedMark);
        await AssertNoMarksAsync(student, locked.Id);

        // The moderator queries one script and returns the batch.
        Assert.True(Assert.Single(await SendAsync<IReadOnlyList<ReviewBatchSummaryResponse>>(moderator, HttpMethod.Get, "/batches", null)).WaitsForYou);
        batch = await BatchAsync(moderator, listed.Id);
        await AssertStatusAsync(HttpStatusCode.BadRequest, moderator, HttpMethod.Post, $"/batches/{listed.Id}/verdict", Verdict(batch, locked.Id, "Query"));
        var stale = batch;
        batch = await SendAsync<ReviewBatchDetailResponse>(moderator, HttpMethod.Post, $"/batches/{listed.Id}/verdict", Verdict(batch, locked.Id, "Query", "SECRET-QUERY"));
        await AssertStatusAsync(HttpStatusCode.Conflict, moderator, HttpMethod.Post, $"/batches/{listed.Id}/verdict", Verdict(stale, locked.Id, "Agree"));
        await AssertStatusAsync(HttpStatusCode.UnprocessableEntity, moderator, HttpMethod.Post, $"/batches/{listed.Id}/accept", new ReviewChangeRequest { RowVersion = batch.RowVersion });
        await AssertStatusAsync(HttpStatusCode.BadRequest, moderator, HttpMethod.Post, $"/batches/{listed.Id}/return", new ReviewCommentRequest { RowVersion = batch.RowVersion });
        batch = await BatchActionAsync(moderator, batch, "return", "Check question 2.");
        Assert.Equal(("Returned", "Check question 2."), (batch.Summary.Status, batch.ReturnComment));

        // The lecturer fixes it and sends it back.
        saved = await ScriptActionAsync(lead, await ScriptAsync(lead, batch, Students[0]), "reopen");
        saved = await SaveAsync(lead, saved, "2", 8m, "SECRET-REASON", "Compare them in more depth.");
        await ScriptActionAsync(lead, saved, "approve");
        batch = await BatchActionAsync(lead, await BatchAsync(lead, listed.Id), "submit");
        Assert.Contains(batch.Sample, item => item.ScriptId == saved.Id);
        Assert.All(batch.Sample, item => Assert.Equal("Pending", item.Verdict));
        await AssertMarkerCannotModerateAsync(markerWithEverything, batch);

        batch = await AgreeAllAsync(moderator, await BatchAsync(moderator, listed.Id));
        batch = await BatchActionAsync(moderator, batch, "accept");
        Assert.Equal("Final", batch.Summary.Status);
        await AssertNoMarksAsync(student, saved.Id);
        await AssertStatusAsync(HttpStatusCode.Forbidden, moderator, HttpMethod.Post, $"/batches/{listed.Id}/release", new ReviewChangeRequest { RowVersion = batch.RowVersion });

        // Released marks reach their own student only, without anything internal.
        batch = await BatchActionAsync(lead, await BatchAsync(lead, listed.Id), "release");
        Assert.Equal("Released", batch.Summary.Status);
        var mark = Assert.Single(await SendToAsync<IReadOnlyList<StudentMarkResponse>>(student, HttpMethod.Get, Marks, null));
        Assert.Equal((saved.Id, "CAT 1", 10m, 12m), (mark.Id, mark.ExamTitle, mark.TotalMarks, mark.MaxMarks));
        var detail = await SendToAsync<StudentMarkDetailResponse>(student, HttpMethod.Get, $"{Marks}/{mark.Id}", null);
        Assert.Equal([("1", 2m, null), ("2", 8m, "Compare them in more depth.")], detail.Answers.Select(answer => (answer.Label, answer.Marks, answer.Comment)));
        await AssertOnlyStudentFieldsAsync(student, mark.Id);

        Assert.Equal(HttpStatusCode.NotFound, (await otherStudent.GetAsync($"{Marks}/{mark.Id}")).StatusCode);
        var otherMark = Assert.Single(await SendToAsync<IReadOnlyList<StudentMarkResponse>>(otherStudent, HttpMethod.Get, Marks, null));
        Assert.NotEqual(mark.Id, otherMark.Id);
        using var absent = Student(tenant, Students[2]);
        Assert.Empty(await SendToAsync<IReadOnlyList<StudentMarkResponse>>(absent, HttpMethod.Get, Marks, null));

        // Neither a staff account nor a student id in the request stands in for the student's own claim.
        using var staff = Client(tenant, TestStaff.Id(tenant, "lead-1"), Everything + "," + SubmissionsAccess.Submit);
        Assert.Equal(HttpStatusCode.Forbidden, (await staff.GetAsync($"{Marks}?studentId={_studentIds[Students[0]]}")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await staff.GetAsync($"{Marks}/{mark.Id}?studentId={_studentIds[Students[0]]}")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await student.GetAsync($"{Root}/batches")).StatusCode);

        // Only a clerk reopens, and the marks vanish from students at once.
        await AssertStatusAsync(HttpStatusCode.Forbidden, lead, HttpMethod.Post, $"/batches/{listed.Id}/reopen", new ReviewCommentRequest { Comment = "Mistake", RowVersion = batch.RowVersion });
        using var clerk = Client(tenant, "clerk-1", Everything);
        batch = await BatchActionAsync(clerk, batch, "reopen", "A page was missed.");
        Assert.Equal("Reviewing", batch.Summary.Status);
        await AssertNoMarksAsync(student, mark.Id);

        var history = await SendAsync<ReviewHistoryResponse>(lead, HttpMethod.Get, $"/batches/{listed.Id}/history?page=1&pageSize=100", null);
        Assert.Equal("Reopened", history.Items[0].Action);
        Assert.Equal(("clerk-1", "A page was missed."), (history.Items[0].UserId, history.Items[0].Comment));
        Assert.Contains(history.Items, item => item.Action == "Released" && item.UserId == TestStaff.Id(tenant, "lead-1"));
        Assert.Equal(history.TotalRecords, history.Items.Count);

        // Having marked an earlier round still counts after a reopen; reopening does not.
        batch = await BatchActionAsync(clerk, batch, "submit");
        await AssertMarkerCannotModerateAsync(markerWithEverything, batch);
        await AssertMarkerCannotModerateAsync(clerk, batch);
        using var secondClerk = Client(tenant, "clerk-2", Everything);
        Assert.Equal("Final", (await BatchActionAsync(secondClerk, await AgreeAllAsync(secondClerk, batch), "accept")).Summary.Status);
    }

    [Fact]
    public async Task FlaggedAnswersMustBeSettledBeforeApproval()
    {
        var tenant = await RegisterAsync();
        var (_, _, batchId) = await ReadyBatchAsync(tenant, "CAT 2", "Draw and explain a stack. [fake-diagram]", scripts: 1);
        await GradeAllAsync(tenant);
        using var lead = Client(tenant, TestStaff.Id(tenant, "lead-1"), Lecturer);
        var batch = await BatchAsync(lead, batchId);
        var flag = Assert.Single(batch.Flags);
        Assert.Equal("2", flag.Label);
        Assert.Contains("diagram", flag.Reason, StringComparison.Ordinal);

        var bulk = await SendAsync<BulkApproveResponse>(lead, HttpMethod.Post, $"/batches/{batch.Summary.Id}/approve-unflagged", null);
        Assert.Equal((0, "Flagged"), (bulk.Approved, Assert.Single(bulk.Skipped).Reason));

        var script = await ScriptAsync(lead, batch, Students[0]);
        Assert.Equal(2m, script.TotalMarks);
        await AssertStatusAsync(HttpStatusCode.UnprocessableEntity, lead, HttpMethod.Post, $"/scripts/{script.Id}/approve", new ReviewChangeRequest { RowVersion = script.RowVersion });
        script = await SaveAsync(lead, script, "2", 10m, null, null);
        Assert.Equal("Accepted", script.Answers.Single(answer => answer.Label == "2").Decision);
        Assert.Equal("Approved", (await ScriptActionAsync(lead, script, "approve")).Status);

        var image = await lead.GetAsync($"{Root}/scripts/{script.Id}/pages/1/image");
        Assert.Equal("image/png", image.Content.Headers.ContentType?.MediaType);
    }

    [Fact]
    public async Task ANewGradeReplacesUntouchedMarksAndIsOfferedOnTouchedOnes()
    {
        var tenant = await RegisterAsync();
        var (_, _, batchId) = await ReadyBatchAsync(tenant, "CAT 3", "Compare stacks and queues.", scripts: 2);
        await GradeAllAsync(tenant);
        using var lead = Client(tenant, TestStaff.Id(tenant, "lead-1"), Lecturer);
        using var second = Client(tenant, "clerk-1", Everything);
        var batch = await BatchAsync(lead, batchId);
        var edited = await SaveAsync(second, await ScriptAsync(second, batch, Students[0]), "2", 4m, "Too generous", null);
        var untouched = await ScriptAsync(lead, batch, Students[1]);

        await RegradeAsync(lead, batchId, Students[0]);
        await RegradeAsync(lead, batchId, Students[1]);

        // While scripts wait to be graded again, bulk approval leaves them alone.
        var waiting = await SendAsync<BulkApproveResponse>(lead, HttpMethod.Post, $"/batches/{batch.Summary.Id}/approve-unflagged", null);
        Assert.Equal((0, 2), (waiting.Approved, waiting.Skipped.Count));
        await GradeAllAsync(tenant);

        batch = await BatchAsync(lead, batchId);
        Assert.True(batch.Scripts.Single(item => item.RegistrationNumber == Students[0]).HasNewGrade);
        Assert.False(batch.Scripts.Single(item => item.RegistrationNumber == Students[1]).HasNewGrade);
        Assert.NotEqual(untouched.RowVersion, (await ScriptAsync(lead, batch, Students[1])).RowVersion);

        var kept = await ScriptAsync(lead, batch, Students[0]);
        Assert.Equal(6m, kept.TotalMarks);
        Assert.Equal(edited.RowVersion, kept.RowVersion);
        kept = await ScriptActionAsync(lead, kept, "approve");
        kept = await ScriptActionAsync(lead, kept, "use-new-grade");
        Assert.Equal(("Open", 12m, false), (kept.Status, kept.TotalMarks, kept.HasNewGrade));
        await AssertStatusAsync(HttpStatusCode.UnprocessableEntity, lead, HttpMethod.Post, $"/scripts/{kept.Id}/use-new-grade", new ReviewChangeRequest { RowVersion = kept.RowVersion });

        Assert.Equal(2, (await SendAsync<BulkApproveResponse>(lead, HttpMethod.Post, $"/batches/{batch.Summary.Id}/approve-unflagged", null)).Approved);
        batch = await BatchActionAsync(lead, await BatchAsync(lead, batchId), "submit");

        // Their edits were replaced by the new grade, but they still helped mark the batch.
        await AssertMarkerCannotModerateAsync(second, batch);
    }

    [Fact]
    public async Task AScriptTheModelWouldNotGradeIsMarkedByHand()
    {
        var tenant = await RegisterAsync();
        var (_, _, batchId) = await ReadyBatchAsync(tenant, "CAT 4 [fake-refuse]", "Compare stacks and queues.", scripts: 1);
        await GradeAllAsync(tenant);
        using var lead = Client(tenant, TestStaff.Id(tenant, "lead-1"), Lecturer);
        var batch = await BatchAsync(lead, batchId);
        var script = await ScriptAsync(lead, batch, Students[0]);
        Assert.True(script.IsMarkedByHand);
        Assert.All(script.Answers, answer => Assert.Null(answer.SuggestedMark));

        var bulk = await SendAsync<BulkApproveResponse>(lead, HttpMethod.Post, $"/batches/{batch.Summary.Id}/approve-unflagged", null);
        Assert.Equal((0, "Missing marks"), (bulk.Approved, Assert.Single(bulk.Skipped).Reason));
        script = await SaveAsync(lead, script, "1", 2m, null, null);
        await AssertStatusAsync(HttpStatusCode.UnprocessableEntity, lead, HttpMethod.Post, $"/scripts/{script.Id}/approve", new ReviewChangeRequest { RowVersion = script.RowVersion });
        script = await SaveAsync(lead, script, "2", 6.5m, null, null);
        Assert.Equal(("Approved", 8.5m), ((script = await ScriptActionAsync(lead, script, "approve")).Status, script.TotalMarks));
        Assert.Equal("InModeration", (await BatchActionAsync(lead, await BatchAsync(lead, batchId), "submit")).Summary.Status);
    }

    [Fact]
    public async Task EarlierRunsGetOneReviewWhenSeveralPeopleOpenItAtOnce()
    {
        var tenant = await RegisterAsync();
        var (_, _, batchId) = await ReadyBatchAsync(tenant, "CAT 5", "Compare stacks and queues.", scripts: 2);
        await GradeAllAsync(tenant);
        await DeleteReviewAsync(batchId);

        // A batch graded before Review existed has no review until someone looks.
        var clients = Enumerable.Range(0, 4).Select(index => Client(tenant, TestStaff.Id(tenant, index % 2 == 0 ? "lead-1" : "moderator-1"), ReviewAccess.View)).ToList();
        var details = await Task.WhenAll(clients.Select(client => BatchAsync(client, batchId)));
        Assert.Single(details.Select(detail => detail.Summary.Id).Distinct());
        Assert.All(details, detail => Assert.Equal(2, detail.Scripts.Count));

        await DeleteReviewAsync(batchId);
        var lists = await Task.WhenAll(clients.Select(client => SendAsync<IReadOnlyList<ReviewBatchSummaryResponse>>(client, HttpMethod.Get, "/batches", null)));
        Assert.Single(lists.Select(list => Assert.Single(list).Id).Distinct());
        Assert.All(lists, list => Assert.Equal(2, list[0].Scripts));
        clients.ForEach(client => client.Dispose());
    }

    [Fact]
    public async Task AScriptThatJoinsLateMustBeReviewedBeforeTheBatchIsSubmitted()
    {
        var tenant = await RegisterAsync();
        var (_, _, batchId) = await ReadyBatchAsync(tenant, "CAT 6", "Compare stacks and queues.", scripts: 2);
        await GradeAllAsync(tenant);
        using var lead = Client(tenant, TestStaff.Id(tenant, "lead-1"), Lecturer);
        var batch = await BatchAsync(lead, batchId);
        await SendAsync<BulkApproveResponse>(lead, HttpMethod.Post, $"/batches/{batch.Summary.Id}/approve-unflagged", null);

        // The review knew one script fewer when the lecturer approved it.
        var missing = batch.Scripts[1].Id;
        await WithReviewsAsync(async db =>
        {
            await db.AnswerReviews.IgnoreQueryFilters().Where(answer => answer.ScriptReviewId == missing).ExecuteDeleteAsync();
            await db.ScriptReviews.IgnoreQueryFilters().Where(script => script.Id == missing).ExecuteDeleteAsync();
        });

        await AssertStatusAsync(HttpStatusCode.UnprocessableEntity, lead, HttpMethod.Post, $"/batches/{batch.Summary.Id}/submit", new ReviewChangeRequest { RowVersion = batch.RowVersion });
        batch = await BatchAsync(lead, batchId);
        Assert.Equal(("Reviewing", 2, 1), (batch.Summary.Status, batch.Summary.Scripts, batch.Summary.Approved));
        await SendAsync<BulkApproveResponse>(lead, HttpMethod.Post, $"/batches/{batch.Summary.Id}/approve-unflagged", null);
        Assert.Equal("InModeration", (await BatchActionAsync(lead, await BatchAsync(lead, batchId), "submit")).Summary.Status);
    }

    [Fact]
    public async Task UnrelatedLecturersOtherTenantsAndUnentitledWorkspacesCannotReachReviews()
    {
        var tenant = await RegisterAsync();
        var (_, _, batchId) = await ReadyBatchAsync(tenant, "CAT 7", "Compare stacks and queues.", scripts: 1);
        await GradeAllAsync(tenant);
        using var lead = Client(tenant, TestStaff.Id(tenant, "lead-1"), Lecturer);
        var batch = await BatchAsync(lead, batchId);
        var script = await ScriptAsync(lead, batch, Students[0]);
        var change = new ReviewChangeRequest { RowVersion = script.RowVersion };

        using var stranger = Client(tenant, "stranger", $"{ReviewAccess.View},{ReviewAccess.Mark},{ReviewAccess.Moderate},{ReviewAccess.Release}");
        await AssertHiddenAsync(stranger, batch, script);
        await AssertStatusAsync(HttpStatusCode.NotFound, stranger, HttpMethod.Post, $"/scripts/{script.Id}/approve", change);
        await AssertStatusAsync(HttpStatusCode.NotFound, stranger, HttpMethod.Post, $"/batches/{batch.Summary.Id}/approve-unflagged", null);

        // Holding a permission is not enough without the role on this course, and the other way round.
        using var moderator = Client(tenant, TestStaff.Id(tenant, "moderator-1"), $"{ReviewAccess.View},{ReviewAccess.Mark},{ReviewAccess.Moderate},{ReviewAccess.Release}");
        await AssertStatusAsync(HttpStatusCode.Forbidden, moderator, HttpMethod.Post, $"/scripts/{script.Id}/approve", change);
        await AssertStatusAsync(HttpStatusCode.Forbidden, moderator, HttpMethod.Put, AnswerPath(script, "2"), new SaveAnswerRequest { Mark = 1m, InternalReason = "x", RowVersion = script.RowVersion });
        using var viewer = Client(tenant, TestStaff.Id(tenant, "lead-1"), ReviewAccess.View);
        await AssertStatusAsync(HttpStatusCode.Forbidden, viewer, HttpMethod.Post, $"/scripts/{script.Id}/approve", change);

        var other = await RegisterAsync();
        using var outsider = Client(other, TestStaff.Id(tenant, "lead-1"), Everything);
        await AssertHiddenAsync(outsider, batch, script);
        using var unentitledReader = Client(await RegisterWithoutReviewAsync(), TestStaff.Id(tenant, "lead-1"), Everything);
        await AssertStatusAsync(HttpStatusCode.Forbidden, unentitledReader, HttpMethod.Get, "/batches", null);
    }

    private static async Task AssertHiddenAsync(HttpClient client, ReviewBatchDetailResponse batch, ReviewScriptDetailResponse script)
    {
        Assert.Empty(await SendAsync<IReadOnlyList<ReviewBatchSummaryResponse>>(client, HttpMethod.Get, "/batches", null));
        await AssertStatusAsync(HttpStatusCode.NotFound, client, HttpMethod.Get, $"/batches/{batch.Summary.Id}", null);
        await AssertStatusAsync(HttpStatusCode.NotFound, client, HttpMethod.Get, $"/batches/{batch.Summary.BatchId}", null);
        await AssertStatusAsync(HttpStatusCode.NotFound, client, HttpMethod.Get, $"/batches/{batch.Summary.Id}/history", null);
        await AssertStatusAsync(HttpStatusCode.NotFound, client, HttpMethod.Get, $"/scripts/{script.Id}", null);
        await AssertStatusAsync(HttpStatusCode.NotFound, client, HttpMethod.Get, $"/scripts/{script.Id}/pages/1/image", null);
    }

    private static async Task AssertMarkerCannotModerateAsync(HttpClient marker, ReviewBatchDetailResponse batch)
    {
        var path = $"/batches/{batch.Summary.Id}";
        var scriptId = batch.Sample[0].ScriptId;
        await AssertStatusAsync(HttpStatusCode.Forbidden, marker, HttpMethod.Post, path + "/verdict", Verdict(batch, scriptId, "Agree"));
        await AssertStatusAsync(HttpStatusCode.Forbidden, marker, HttpMethod.Post, path + "/sample", new AddToSampleRequest { ScriptId = scriptId, RowVersion = batch.RowVersion });
        await AssertStatusAsync(HttpStatusCode.Forbidden, marker, HttpMethod.Post, path + "/accept", new ReviewChangeRequest { RowVersion = batch.RowVersion });
        await AssertStatusAsync(HttpStatusCode.Forbidden, marker, HttpMethod.Post, path + "/return", new ReviewCommentRequest { Comment = "No", RowVersion = batch.RowVersion });
    }

    private static async Task AssertNoMarksAsync(HttpClient student, Guid scriptId)
    {
        Assert.Empty(await SendToAsync<IReadOnlyList<StudentMarkResponse>>(student, HttpMethod.Get, Marks, null));
        Assert.Equal(HttpStatusCode.NotFound, (await student.GetAsync($"{Marks}/{scriptId}")).StatusCode);
    }

    private static async Task AssertOnlyStudentFieldsAsync(HttpClient student, Guid id)
    {
        using var document = JsonDocument.Parse(await student.GetStringAsync($"{Marks}/{id}"));
        var data = document.RootElement.GetProperty("data");
        Assert.Equal(["answers", "summary"], data.EnumerateObject().Select(item => item.Name).Order());
        Assert.Equal(["courseCode", "courseTitle", "examTitle", "id", "maxMarks", "releasedAt", "termName", "totalMarks"],
            data.GetProperty("summary").EnumerateObject().Select(item => item.Name).Order(StringComparer.Ordinal));

        Assert.All(data.GetProperty("answers").EnumerateArray(), answer =>
            Assert.All(answer.EnumerateObject(), item => Assert.Contains(item.Name, new[] { "comment", "label", "marks", "maxMarks" })));

        Assert.DoesNotContain("SECRET", data.GetRawText(), StringComparison.Ordinal);
    }

    private Task DeleteReviewAsync(Guid batchId)
    {
        return WithReviewsAsync(async db =>
        {
            var ids = await db.BatchReviews.IgnoreQueryFilters().Where(review => review.BatchId == batchId).Select(review => review.Id).ToListAsync();
            await db.ScriptReviews.IgnoreQueryFilters().Where(script => ids.Contains(script.BatchReviewId)).ExecuteDeleteAsync();
            await db.BatchReviews.IgnoreQueryFilters().Where(review => ids.Contains(review.Id)).ExecuteDeleteAsync();
        });
    }

    private async Task<Guid> RegisterWithoutReviewAsync()
    {
        var tenant = Guid.CreateVersion7();
        await factory.RegisterTenantAsync(tenant, AcademicRegistryAccess.ModuleKey, AssessmentAccess.ModuleKey, IntakeAccess.ModuleKey, GradingAccess.ModuleKey);
        return tenant;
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
        return (offeringId, examId, await UploadBatchAsync(tenant, examId, skip: 0, scripts));
    }

    /// <summary>Takes in the booklets of some of the exam's students, ready for grading.</summary>
    private async Task<Guid> UploadBatchAsync(Guid tenant, Guid examId, int skip, int scripts)
    {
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

        foreach (var pdf in SplitByStudent(booklets).Skip(skip).Take(scripts))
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
        return batch.Summary.Id;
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
            var entry = await AcademicRegistryApiTests.PostAsync<RosterEntryResponse>(registry, $"/offerings/{id}/roster/students",
                new EnrollStudentRequest { RegistrationNumber = Students[index], FullName = $"Student {index + 1}" });

            _studentIds[Students[index]] = entry.StudentId;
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

    private HttpClient Student(Guid tenant, string registrationNumber)
    {
        var client = Client(tenant, "account-" + registrationNumber, SubmissionsAccess.Submit);
        client.DefaultRequestHeaders.Add("X-Test-StudentId", _studentIds[registrationNumber].ToString());
        return client;
    }

    /// <summary>Grades everything queued, resuming runs the test cost limit pauses.</summary>
    private async Task GradeAllAsync(Guid tenant)
    {
        using var lead = Client(tenant, TestStaff.Id(tenant, "lead-1"), Lecturer);

        for (var pass = 0; pass < 5; pass++)
        {
            await GradeAsync(tenant);
            var runs = (await SendToAsync<AcademicPage<GradingRunSummaryResponse>>(lead, HttpMethod.Get, "/api/v1/grading/runs", null)).Items;

            foreach (var run in runs.Where(run => run.Status == "Paused"))
            {
                await SendToAsync<GradingRunDetailResponse>(lead, HttpMethod.Post, $"/api/v1/grading/runs/{run.Id}/resume", null);
            }

            if (runs.All(run => run.Status is "Completed" or "CompletedWithReview"))
            {
                return;
            }
        }

        Assert.Fail("Grading did not finish.");
    }

    private static async Task RegradeAsync(HttpClient lead, Guid batchId, string registrationNumber)
    {
        var runs = (await SendToAsync<AcademicPage<GradingRunSummaryResponse>>(lead, HttpMethod.Get, "/api/v1/grading/runs", null)).Items;
        var run = await SendToAsync<GradingRunDetailResponse>(lead, HttpMethod.Get, $"/api/v1/grading/runs/{runs.Single(item => item.BatchId == batchId).Id}", null);
        var grade = run.Scripts.Single(script => script.RegistrationNumber == registrationNumber);
        await SendToAsync<ScriptGradeSummaryResponse>(lead, HttpMethod.Post, $"/api/v1/grading/scripts/{grade.Id}/regrade", null);
    }

    private static Task<ReviewBatchDetailResponse> BatchAsync(HttpClient client, Guid id)
    {
        return SendAsync<ReviewBatchDetailResponse>(client, HttpMethod.Get, $"/batches/{id}", null);
    }

    private static async Task<ReviewScriptDetailResponse> ScriptAsync(HttpClient client, ReviewBatchDetailResponse batch, string registrationNumber)
    {
        var script = batch.Scripts.Single(item => item.RegistrationNumber == registrationNumber);
        return await SendAsync<ReviewScriptDetailResponse>(client, HttpMethod.Get, $"/scripts/{script.Id}", null);
    }

    private static Task<ReviewScriptDetailResponse> SaveAsync(HttpClient client, ReviewScriptDetailResponse script, string label, decimal? mark, string? reason, string? comment)
    {
        return SendAsync<ReviewScriptDetailResponse>(client, HttpMethod.Put, AnswerPath(script, label),
            new SaveAnswerRequest { Mark = mark, InternalReason = reason, StudentComment = comment, RowVersion = script.RowVersion });
    }

    private static string AnswerPath(ReviewScriptDetailResponse script, string label)
    {
        return $"/scripts/{script.Id}/answers/{script.Answers.Single(answer => answer.Label == label).Id}";
    }

    private static Task<ReviewScriptDetailResponse> ScriptActionAsync(HttpClient client, ReviewScriptDetailResponse script, string action)
    {
        return SendAsync<ReviewScriptDetailResponse>(client, HttpMethod.Post, $"/scripts/{script.Id}/{action}", new ReviewChangeRequest { RowVersion = script.RowVersion });
    }

    private static Task<ReviewBatchDetailResponse> BatchActionAsync(HttpClient client, ReviewBatchDetailResponse batch, string action, string? comment = null)
    {
        object body = comment is null
            ? new ReviewChangeRequest { RowVersion = batch.RowVersion }
            : new ReviewCommentRequest { RowVersion = batch.RowVersion, Comment = comment };

        return SendAsync<ReviewBatchDetailResponse>(client, HttpMethod.Post, $"/batches/{batch.Summary.Id}/{action}", body);
    }

    private static RecordVerdictRequest Verdict(ReviewBatchDetailResponse batch, Guid scriptId, string verdict, string? comment = null)
    {
        return new RecordVerdictRequest { ScriptId = scriptId, Verdict = verdict, Comment = comment, RowVersion = batch.RowVersion };
    }

    private static async Task<ReviewBatchDetailResponse> AgreeAllAsync(HttpClient moderator, ReviewBatchDetailResponse batch)
    {
        foreach (var item in batch.Sample)
        {
            batch = await SendAsync<ReviewBatchDetailResponse>(moderator, HttpMethod.Post, $"/batches/{batch.Summary.Id}/verdict", Verdict(batch, item.ScriptId, "Agree"));
        }

        return batch;
    }

    private async Task WithReviewsAsync(Func<ReviewDBContext, Task> action)
    {
        using var scope = factory.Services.CreateScope();
        await action(scope.ServiceProvider.GetRequiredService<ReviewDBContext>());
    }

    private async Task<Guid> RegisterAsync()
    {
        var tenant = Guid.CreateVersion7();
        await factory.RegisterTenantAsync(tenant, AcademicRegistryAccess.ModuleKey, AssessmentAccess.ModuleKey, IntakeAccess.ModuleKey, GradingAccess.ModuleKey,
            ReviewAccess.ModuleKey, SubmissionsAccess.ModuleKey);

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
