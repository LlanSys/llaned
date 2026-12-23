using System.Globalization;
using LE.Application.Features.Grading.Contracts;
using LE.Application.Features.Intake.Grading;
using LE.Application.Features.Review.Common;
using LE.Domain.Features.Review.Batches.Entities;
using LE.Domain.Features.Review.Batches.Enums;
using LE.Domain.Features.Review.Common;
using LE.Domain.Features.Review.Contracts;
using LE.Domain.Features.Review.Scripts.Entities;
using LE.SharedKernel.Dtos.Common;
using LE.SharedKernel.Features.Review.Scripts.Dtos;
using MediatR;

namespace LE.Application.Features.Review.Scripts;

/// <summary>Script reads, page images, marking and approval, each behind the offering's row-level rule.</summary>
internal sealed class ReviewScriptHandler(IReviewUnitOfWork unit, ISender sender, IGradingPageSource pageSource, TimeProvider clock)
    : IRequestHandler<GetReviewScriptQuery, AppResponse<ReviewScriptDetailResponse>>,
        IRequestHandler<GetReviewScriptPageQuery, AppResponse<GradingImageFile>>,
        IRequestHandler<SaveAnswerCommand, AppResponse<ReviewScriptDetailResponse>>,
        IRequestHandler<ApproveScriptCommand, AppResponse<ReviewScriptDetailResponse>>,
        IRequestHandler<ReopenScriptCommand, AppResponse<ReviewScriptDetailResponse>>,
        IRequestHandler<UseNewGradeCommand, AppResponse<ReviewScriptDetailResponse>>
{
    public async Task<AppResponse<ReviewScriptDetailResponse>> Handle(GetReviewScriptQuery request, CancellationToken cancellationToken)
    {
        var (script, review, offering, problem) = await ReviewViews.LoadScriptAsync(unit, sender, request.Actor, request.ScriptReviewId,
            ReviewCapability.View, cancellationToken).ConfigureAwait(false);

        if (problem is null && review!.HidesMarksFrom(request.Actor.UserId))
        {
            problem = AppError.Forbidden("You are this exam's second marker, so the first marks stay hidden until moderation.");
        }

        return problem is not null
            ? AppResponses.Failure<ReviewScriptDetailResponse>(problem)
            : AppResponses.Success(await ReviewViews.ScriptDetailAsync(unit, sender, script!, review!, offering, request.Actor, cancellationToken)
                .ConfigureAwait(false));
    }

    public async Task<AppResponse<GradingImageFile>> Handle(GetReviewScriptPageQuery request, CancellationToken cancellationToken)
    {
        var (script, review, _, problem) = await ReviewViews.LoadScriptAsync(unit, sender, request.Actor, request.ScriptReviewId, ReviewCapability.View,
            cancellationToken).ConfigureAwait(false);

        if (problem is not null)
        {
            return AppResponses.Failure<GradingImageFile>(problem);
        }

        var batch = (await sender.Send(new GetScriptsForGradingQuery(review!.BatchId, [script!.ScriptId]), cancellationToken).ConfigureAwait(false)).Data;
        var source = batch?.Scripts.FirstOrDefault(item => item.ScriptId == script.ScriptId);
        var page = source is null ? null : await pageSource.LoadPageAsync(source, request.PageNumber, cancellationToken).ConfigureAwait(false);

        return page is null
            ? AppResponses.NotFound<GradingImageFile>("Page image not found.")
            : AppResponses.Success(new GradingImageFile(page.Png.ToArray(), "image/png", $"page-{request.PageNumber:D3}.png"));
    }

    public Task<AppResponse<ReviewScriptDetailResponse>> Handle(SaveAnswerCommand request, CancellationToken cancellationToken)
    {
        return ChangeAsync(request.Actor, request.ScriptReviewId, request.Request.RowVersion, "Saved.", (script, review, now) =>
        {
            var before = script.Answers.FirstOrDefault(answer => answer.Id == request.AnswerReviewId)?.FinalMark;
            var answer = script.SaveAnswer(request.AnswerReviewId, request.Request.Mark, request.Request.InternalReason, request.Request.StudentComment);
            var change = before == answer.FinalMark ? null : $"Mark changed from {Mark(before)} to {Mark(answer.FinalMark)}.";
            review.RecordMarking(request.Actor.UserId, ReviewActionKind.AnswerSaved, $"{script.RegistrationNumber}, question {answer.Label}", change, now);
            return Task.CompletedTask;
        }, cancellationToken);
    }

    public Task<AppResponse<ReviewScriptDetailResponse>> Handle(ApproveScriptCommand request, CancellationToken cancellationToken)
    {
        return ChangeAsync(request.Actor, request.ScriptReviewId, request.Request.RowVersion, "Script approved.", (script, review, now) =>
        {
            script.Approve(request.Actor.UserId, now);
            review.RecordMarking(request.Actor.UserId, ReviewActionKind.ScriptApproved, script.RegistrationNumber, null, now);
            return Task.CompletedTask;
        }, cancellationToken);
    }

    public Task<AppResponse<ReviewScriptDetailResponse>> Handle(ReopenScriptCommand request, CancellationToken cancellationToken)
    {
        return ChangeAsync(request.Actor, request.ScriptReviewId, request.Request.RowVersion, "Script reopened.", (script, review, now) =>
        {
            script.Reopen();
            review.RecordMarking(request.Actor.UserId, ReviewActionKind.ScriptReopened, script.RegistrationNumber, null, now);
            return Task.CompletedTask;
        }, cancellationToken);
    }

    public Task<AppResponse<ReviewScriptDetailResponse>> Handle(UseNewGradeCommand request, CancellationToken cancellationToken)
    {
        return ChangeAsync(request.Actor, request.ScriptReviewId, request.Request.RowVersion, "New grade used.", async (script, review, now) =>
        {
            var source = await ReviewSync.SourceAsync(sender, review.BatchId, script.ScriptId, cancellationToken).ConfigureAwait(false)
                ?? throw new ReviewRuleException("This script is no longer part of the batch.");

            script.UseNewGrade(source);
            review.RecordMarking(request.Actor.UserId, ReviewActionKind.NewGradeUsed, script.RegistrationNumber, null, now);
        }, cancellationToken);
    }

    private static string Mark(decimal? value)
    {
        return value?.ToString("0.##", CultureInfo.InvariantCulture) ?? "no mark";
    }

    private Task<AppResponse<ReviewScriptDetailResponse>> ChangeAsync(
        ReviewActor actor,
        Guid scriptReviewId,
        string rowVersion,
        string message,
        Func<ScriptReview, BatchReview, DateTimeOffset, Task> change,
        CancellationToken cancellationToken)
    {
        return ReviewOutcome.RunAsync(async () =>
        {
            var (script, review, offering, problem) = await ReviewViews.LoadScriptAsync(unit, sender, actor, scriptReviewId, ReviewCapability.Mark,
                cancellationToken).ConfigureAwait(false);

            if (problem is not null)
            {
                return AppResponses.Failure<ReviewScriptDetailResponse>(problem);
            }

            ReviewOutcome.EnsureVersion(script!, rowVersion);
            await change(script!, review!, clock.GetUtcNow()).ConfigureAwait(false);
            await unit.SaveAsync(cancellationToken).ConfigureAwait(false);
            await unit.PublishCommittedEventsAsync(cancellationToken).ConfigureAwait(false);

            return AppResponses.Success(message, await ReviewViews.ScriptDetailAsync(unit, sender, script!, review!, offering, actor, cancellationToken)
                .ConfigureAwait(false));
        });
    }
}
