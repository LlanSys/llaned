using System.Net;
using System.Net.Http.Json;
using LE.SharedKernel.Features.AcademicRegistry.Common.Dtos;
using LE.SharedKernel.Features.AcademicRegistry;
using LE.SharedKernel.Features.AcademicRegistry.Offerings.Dtos;
using LE.SharedKernel.Features.Grading.Runs.Dtos;
using LE.SharedKernel.Features.Grading.Scripts.Dtos;
using LE.SharedKernel.Features.Review.Batches.Dtos;
using LE.SharedKernel.Features.Review.Common.Dtos;
using LE.SharedKernel.Features.Review.Offline;
using LE.SharedKernel.Features.Review.Scripts.Dtos;
using LE.SharedKernel.Features.Review.SecondMarkings.Dtos;
using LE.SharedKernel.Features.Submissions.Marks.Dtos;
using LE.Tests.Integration.Features.AcademicRegistry;
using LE.Tests.Integration.TestFixtures;

namespace LE.Tests.Integration.Features.Review;

/// <summary>Second marking end to end: a blind second mark, then the average, an agreement or a third marker's decision.</summary>
public sealed partial class ReviewApiTests
{
    [Fact]
    public async Task ASecondMarkerMarksBlindAndEveryScriptSettlesBeforeModeration()
    {
        var tenant = await RegisterAsync();
        var (offeringId, _, batchId) = await ReadyBatchAsync(tenant, "Main Exam", "Compare stacks and queues.", scripts: 3);
        await GradeAllAsync(tenant);
        await AssignAsync(tenant, offeringId, "second-1", "third-1");
        using var lead = Client(tenant, TestStaff.Id(tenant, "lead-1"), Lecturer);
        using var second = Client(tenant, TestStaff.Id(tenant, "second-1"), Lecturer);
        using var third = Client(tenant, TestStaff.Id(tenant, "third-1"), Lecturer);
        using var moderator = Client(tenant, TestStaff.Id(tenant, "moderator-1"), Moderating);
        using var student = Student(tenant, Students[1]);
        var batch = await BatchAsync(lead, batchId);
        var id = batch.Summary.Id;
        Assert.Equal("Off", batch.SecondMarking!.Scope);

        // Only the lead sets it up, and only with lecturers on the course.
        var plan = Plan(tenant, batch, "second-1", "third-1");
        await AssertStatusAsync(HttpStatusCode.Forbidden, second, HttpMethod.Put, $"/batches/{id}/second-marking", plan);
        await AssertStatusAsync(HttpStatusCode.UnprocessableEntity, lead, HttpMethod.Put, $"/batches/{id}/second-marking", Plan(tenant, batch, "stranger", null));
        Assert.Equal(4, (await SendAsync<IReadOnlyList<SecondMarkerCandidateResponse>>(lead, HttpMethod.Get, $"/batches/{id}/second-marking/markers", null)).Count);
        batch = await SendAsync<ReviewBatchDetailResponse>(lead, HttpMethod.Put, $"/batches/{id}/second-marking", plan);
        Assert.Equal(("All", 5m), (batch.SecondMarking!.Scope, batch.SecondMarking.TolerancePercent));

        // The second marker cannot hold an offline copy, which would carry the first marks.
        await SetOfflineMarkingAsync(tenant, OfflineMarking.SettingOn);
        var offline = await second.PostAsJsonAsync(Root + Offline + "/checkouts", Take(batchId, notice: true));
        Assert.Equal(HttpStatusCode.Forbidden, offline.StatusCode);
        Assert.Contains("Second marking is online only", await offline.Content.ReadAsStringAsync(), StringComparison.Ordinal);

        // From now on neither Review nor Grading tells the second marker anything about the marks.
        await AssertBlindAsync(second, lead, batch);
        await SendAsync<BulkApproveResponse>(lead, HttpMethod.Post, $"/batches/{id}/approve-unflagged", null);
        batch = await BatchActionAsync(lead, await BatchAsync(lead, id), "submit");
        Assert.Equal(("InSecondMarking", 3, 0), (batch.Summary.Status, batch.SecondMarking!.Scripts.Count, batch.Sample.Count));
        await AssertBlindAsync(second, lead, batch);
        Assert.True(Assert.Single(await SendAsync<IReadOnlyList<ReviewBatchSummaryResponse>>(second, HttpMethod.Get, "/batches", null)).WaitsForYou);

        // Close totals settle on the average.
        var first = await FinishAsync(second, lead, batch, Students[0], 9.5m);
        Assert.Equal(("Settled", "Averaged", 12m, 11.5m, 11.75m), (first.Status, first.Outcome, first.FirstTotal, first.SecondTotal, first.SettledTotal));

        // The markers agree the next one: only the other marker can accept a suggestion.
        var differs = await FinishAsync(second, lead, batch, Students[1], 5m);
        Assert.Equal(("Differs", 12m, 7m), (differs.Status, differs.FirstTotal, differs.SecondTotal));
        differs = await SecondActionAsync(second, differs, "propose", Settle(differs, 8m, "The comparison is thin"));
        await AssertStatusAsync(HttpStatusCode.UnprocessableEntity, second, HttpMethod.Post, $"/scripts/{differs.ScriptId}/second-marking/accept",
            new ReviewChangeRequest { RowVersion = differs.RowVersion });

        await AssertStatusAsync(HttpStatusCode.Forbidden, third, HttpMethod.Post, $"/scripts/{differs.ScriptId}/second-marking/accept",
            new ReviewChangeRequest { RowVersion = differs.RowVersion });

        differs = await SecondActionAsync(lead, differs, "accept", new ReviewChangeRequest { RowVersion = differs.RowVersion });
        Assert.Equal(("Settled", "Agreed", 10m), (differs.Status, differs.Outcome, differs.SettledTotal));

        // The third marker decides the last one, which moves the batch to moderation.
        var disputed = await FinishAsync(second, lead, batch, Students[2], 0m);
        disputed = await SecondActionAsync(lead, disputed, "third-marker", new ReviewCommentRequest { RowVersion = disputed.RowVersion, Comment = "We cannot agree" });
        await AssertStatusAsync(HttpStatusCode.Forbidden, lead, HttpMethod.Post, $"/scripts/{disputed.ScriptId}/second-marking/decide", Settle(disputed, 9m, "Mine"));
        disputed = await SecondActionAsync(third, disputed, "decide", Settle(disputed, 6m, "Half the points are there"));
        Assert.Equal(("Settled", "ThirdMarker", 8m), (disputed.Status, disputed.Outcome, disputed.SettledTotal));

        batch = await BatchAsync(moderator, id);
        Assert.Equal(("InModeration", 3), (batch.Summary.Status, batch.Sample.Count));
        Assert.Equal([11.75m, 10m, 8m], Students.Select(number => batch.Scripts.Single(script => script.RegistrationNumber == number).TotalMarks));

        // Nobody who marked may moderate, whatever permissions they hold.
        foreach (var name in new[] { "lead-1", "second-1", "third-1" })
        {
            using var marker = Client(tenant, TestStaff.Id(tenant, name), Everything);
            await AssertMarkerCannotModerateAsync(marker, batch);
        }

        // Both original marks stay in the history, and the second marker may now read it all.
        var history = await SendAsync<ReviewHistoryResponse>(second, HttpMethod.Get, $"/batches/{id}/history", null);
        Assert.Contains(history.Items, item => item.Action == "SecondMarkingSettled" && item.Comment == "First 12, second 7, settled 10. The comparison is thin");

        // The student's question marks add up to the agreed total.
        batch = await BatchActionAsync(moderator, await AgreeAllAsync(moderator, batch), "accept");
        await BatchActionAsync(lead, batch, "release");
        var released = Assert.Single(await SendToAsync<IReadOnlyList<StudentMarkResponse>>(student, HttpMethod.Get, Marks, null));
        var detail = await SendToAsync<StudentMarkDetailResponse>(student, HttpMethod.Get, $"{Marks}/{released.Id}", null);
        Assert.Equal((10m, 10m), (released.TotalMarks, detail.Answers.Sum(answer => answer.Marks)));
    }

    [Fact]
    public async Task TheChoiceCoversTheExamsOtherAndLaterBatches()
    {
        var tenant = await RegisterAsync();
        var (offeringId, examId, batchId) = await ReadyBatchAsync(tenant, "Main Exam", "Compare stacks and queues.", scripts: 1);
        var otherId = await UploadBatchAsync(tenant, examId, skip: 1, scripts: 1);
        await GradeAllAsync(tenant);
        await AssignAsync(tenant, offeringId, "second-1", "third-1");
        using var lead = Client(tenant, TestStaff.Id(tenant, "lead-1"), Lecturer);
        using var second = Client(tenant, TestStaff.Id(tenant, "second-1"), Lecturer);
        await BatchAsync(lead, otherId);
        var batch = await BatchAsync(lead, batchId);
        await SendAsync<ReviewBatchDetailResponse>(lead, HttpMethod.Put, $"/batches/{batch.Summary.Id}/second-marking", Plan(tenant, batch, "second-1", null));
        Assert.Equal("All", (await BatchAsync(lead, otherId)).SecondMarking!.Scope);

        // A later batch is hidden in Grading before it has a review, and its review copies the choice.
        var laterId = await UploadBatchAsync(tenant, examId, skip: 2, scripts: 1);
        await GradeAllAsync(tenant);
        await DeleteReviewAsync(laterId);
        Assert.Contains((await SendToAsync<AcademicPage<GradingRunSummaryResponse>>(lead, HttpMethod.Get, "/api/v1/grading/runs", null)).Items, run => run.BatchId == laterId);
        Assert.Empty((await SendToAsync<AcademicPage<GradingRunSummaryResponse>>(second, HttpMethod.Get, "/api/v1/grading/runs", null)).Items);
        var later = await BatchAsync(second, laterId);
        Assert.Equal(("All", true), (later.SecondMarking!.Scope, later.SecondMarking.MarksHidden));
        Assert.Equal(TestStaff.Id(tenant, "second-1"), later.SecondMarking.SecondMarkerId);
    }

    private async Task AssignAsync(Guid tenant, Guid offeringId, params string[] names)
    {
        await factory.CreateStaffAsync(tenant, names);
        using var registry = Client(tenant, "registry-admin", string.Join(',', AcademicRegistryAccess.Permissions));

        foreach (var name in names)
        {
            await AcademicRegistryApiTests.PostAsync<OfferingDetailResponse>(registry, $"/offerings/{offeringId}/lecturers",
                new AssignLecturerRequest { UserId = TestStaff.Id(tenant, name), Role = "Assistant" });
        }
    }

    /// <summary>The lead sees marks where the second marker sees none, in Review, its history and Grading.</summary>
    private static async Task AssertBlindAsync(HttpClient second, HttpClient lead, ReviewBatchDetailResponse batch)
    {
        var id = batch.Summary.Id;
        Assert.Contains((await BatchAsync(lead, id)).Scripts, script => script.TotalMarks == 12m);
        var seen = await BatchAsync(second, id);
        Assert.True(seen.SecondMarking!.MarksHidden);
        Assert.False(seen.Permissions.CanMark);
        Assert.All(seen.Scripts, script => Assert.Equal((0m, 0), (script.TotalMarks, script.Flags)));
        Assert.Empty(seen.Flags);
        Assert.All(seen.SecondMarking.Scripts, script => Assert.Null(script.FirstTotal));
        Assert.All((await SendAsync<ReviewHistoryResponse>(second, HttpMethod.Get, $"/batches/{id}/history", null)).Items, item => Assert.Null(item.Comment));

        // Refused before the marks are checked, so no message can hint at the suggestion.
        var script = await ScriptAsync(lead, batch, Students[0]);
        await AssertStatusAsync(HttpStatusCode.Forbidden, second, HttpMethod.Get, $"/scripts/{script.Id}", null);
        await AssertStatusAsync(HttpStatusCode.Forbidden, second, HttpMethod.Put, AnswerPath(script, "2"), new SaveAnswerRequest { Mark = 7m, RowVersion = script.RowVersion });
        await AssertStatusAsync(HttpStatusCode.Forbidden, second, HttpMethod.Post, $"/batches/{id}/approve-unflagged", null);

        var run = Assert.Single((await SendToAsync<AcademicPage<GradingRunSummaryResponse>>(lead, HttpMethod.Get, "/api/v1/grading/runs", null)).Items);
        var grade = (await SendToAsync<GradingRunDetailResponse>(lead, HttpMethod.Get, $"/api/v1/grading/runs/{run.Id}", null)).Scripts[0];
        await SendToAsync<ScriptGradeDetailResponse>(lead, HttpMethod.Get, $"/api/v1/grading/scripts/{grade.Id}", null);
        Assert.Empty((await SendToAsync<AcademicPage<GradingRunSummaryResponse>>(second, HttpMethod.Get, "/api/v1/grading/runs", null)).Items);
        Assert.Equal(HttpStatusCode.Forbidden, (await second.GetAsync($"/api/v1/grading/runs/{run.Id}")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await second.GetAsync($"/api/v1/grading/scripts/{grade.Id}")).StatusCode);
    }

    /// <summary>Marks question 1 in full and the essay as given. The first marks appear only once the script is finished.</summary>
    private static async Task<SecondMarkingDetailResponse> FinishAsync(HttpClient second, HttpClient lead, ReviewBatchDetailResponse batch, string registrationNumber, decimal essay)
    {
        var path = $"/scripts/{batch.Scripts.Single(script => script.RegistrationNumber == registrationNumber).Id}/second-marking";
        var marking = await SendAsync<SecondMarkingDetailResponse>(second, HttpMethod.Get, path, null);
        await AssertStatusAsync(HttpStatusCode.UnprocessableEntity, second, HttpMethod.Post, path + "/finish", new ReviewChangeRequest { RowVersion = marking.RowVersion });

        foreach (var (label, mark) in new[] { ("1", 2m), ("2", essay) })
        {
            marking = await SendAsync<SecondMarkingDetailResponse>(second, HttpMethod.Put, $"{path}/answers/{marking.Answers.Single(answer => answer.Label == label).AnswerId}",
                new SaveSecondMarkRequest { Mark = mark, RowVersion = marking.RowVersion });
        }

        Assert.Null(marking.FirstTotal);
        Assert.All(marking.Answers, answer => Assert.Null(answer.FirstMark));
        var asLead = await SendAsync<SecondMarkingDetailResponse>(lead, HttpMethod.Get, path, null);
        Assert.All(asLead.Answers, answer => Assert.Null(answer.Mark));
        await AssertStatusAsync(HttpStatusCode.Forbidden, lead, HttpMethod.Post, path + "/finish", new ReviewChangeRequest { RowVersion = marking.RowVersion });
        return await SecondActionAsync(second, marking, "finish", new ReviewChangeRequest { RowVersion = marking.RowVersion });
    }

    private static Task<SecondMarkingDetailResponse> SecondActionAsync(HttpClient client, SecondMarkingDetailResponse marking, string action, object body)
    {
        return SendAsync<SecondMarkingDetailResponse>(client, HttpMethod.Post, $"/scripts/{marking.ScriptId}/second-marking/{action}", body);
    }

    private static PlanSecondMarkingRequest Plan(Guid tenant, ReviewBatchDetailResponse batch, string second, string? third)
    {
        return new PlanSecondMarkingRequest
        {
            Scope = "All",
            SecondMarkerId = TestStaff.Id(tenant, second),
            ThirdMarkerId = third is null ? null : TestStaff.Id(tenant, third),
            RowVersion = batch.RowVersion
        };
    }

    private static SettleMarksRequest Settle(SecondMarkingDetailResponse marking, decimal essay, string reason)
    {
        return new SettleMarksRequest
        {
            Marks = marking.Answers.Select(answer => new SettledMarkRequest { AnswerId = answer.AnswerId, Mark = answer.Label == "1" ? 2m : essay }).ToList(),
            Reason = reason,
            RowVersion = marking.RowVersion
        };
    }
}
