using LE.Application.Features.Assessment.Grading;
using LE.Application.Features.Grading.Common;
using LE.Application.Features.Grading.Contracts;
using LE.Application.Features.Intake.Grading;
using LE.Domain.Features.Grading.Contracts;
using LE.Domain.Features.Grading.Scripts.Entities;
using LE.Domain.Features.Grading.Scripts.Enums;
using LE.SharedKernel.Dtos.Common;
using LE.SharedKernel.Features.Grading.Scripts.Dtos;
using MediatR;

namespace LE.Application.Features.Grading.Scripts;

/// <summary>Script grade reads, history, page images and re-grading, each behind the offering's row-level rule.</summary>
internal sealed class ScriptGradeHandler(IGradingUnitOfWork unit, ISender sender, IGradeBlinding blinding, IGradingPageSource pageSource, TimeProvider clock)
    : IRequestHandler<GetScriptGradeQuery, AppResponse<ScriptGradeDetailResponse>>,
        IRequestHandler<GetScriptGradeHistoryQuery, AppResponse<IReadOnlyList<ScriptGradeSummaryResponse>>>,
        IRequestHandler<GetScriptGradePageQuery, AppResponse<GradingImageFile>>,
        IRequestHandler<RegradeScriptCommand, AppResponse<ScriptGradeSummaryResponse>>
{
    public async Task<AppResponse<ScriptGradeDetailResponse>> Handle(GetScriptGradeQuery request, CancellationToken cancellationToken)
    {
        var (grade, _, problem) = await GradingViews.LoadGradeAsync(unit, sender, blinding, request.Actor, request.ScriptGradeId, cancellationToken)
            .ConfigureAwait(false);

        if (problem is not null)
        {
            return AppResponses.Failure<ScriptGradeDetailResponse>(problem);
        }

        var names = await GradingViews.StudentNamesAsync(sender, grade!.CourseOfferingId, cancellationToken).ConfigureAwait(false);
        var late = await GradingViews.LateScriptsAsync(sender, grade.BatchId, cancellationToken).ConfigureAwait(false);
        var scheme = (await sender.Send(new GetMarkingSchemeForGradingQuery(grade.ExamId, grade.SchemeVersion), cancellationToken)
            .ConfigureAwait(false)).Data;

        return AppResponses.Success(GradingViews.GradeDetail(grade, names.GetValueOrDefault(grade.StudentId), request.Actor, late.Contains(grade.ScriptId),
            scheme?.Targets));
    }

    public async Task<AppResponse<IReadOnlyList<ScriptGradeSummaryResponse>>> Handle(GetScriptGradeHistoryQuery request, CancellationToken cancellationToken)
    {
        var rows = await GradingViews.RowsAsync(unit, query => query.Where(grade => grade.ScriptId == request.ScriptId), cancellationToken)
            .ConfigureAwait(false);

        if (rows.Count == 0)
        {
            return AppResponses.NotFound<IReadOnlyList<ScriptGradeSummaryResponse>>(GradingViews.GradeNotFound);
        }

        var source = await unit.ScriptGrades.FirstOrDefaultAsync(query => query.Where(grade => grade.ScriptId == request.ScriptId)
            .Select(grade => new { grade.CourseOfferingId, grade.BatchId, grade.ExamId }), cancellationToken).ConfigureAwait(false);

        var offeringId = source!.CourseOfferingId;
        var offering = await GradingViews.OfferingAsync(sender, offeringId, request.Actor.UserId, cancellationToken).ConfigureAwait(false);

        if (!GradingAccessRules.Allows(request.Actor, offering))
        {
            return AppResponses.NotFound<IReadOnlyList<ScriptGradeSummaryResponse>>(GradingViews.GradeNotFound);
        }

        if (await GradingViews.IsHiddenAsync(blinding, request.Actor, source.BatchId, source.ExamId, cancellationToken).ConfigureAwait(false))
        {
            return AppResponses.Failure<IReadOnlyList<ScriptGradeSummaryResponse>>(AppError.Forbidden(GradingViews.Hidden));
        }

        var names = await GradingViews.StudentNamesAsync(sender, offeringId, cancellationToken).ConfigureAwait(false);
        IReadOnlyList<ScriptGradeSummaryResponse> result = rows.OrderByDescending(row => row.CreatedAt).ThenByDescending(row => row.Id)
            .Select(row => GradingViews.ToSummary(row, names)).ToList();

        return AppResponses.Success(result);
    }

    public async Task<AppResponse<GradingImageFile>> Handle(GetScriptGradePageQuery request, CancellationToken cancellationToken)
    {
        var (grade, _, problem) = await GradingViews.LoadGradeAsync(unit, sender, blinding, request.Actor, request.ScriptGradeId, cancellationToken)
            .ConfigureAwait(false);

        if (problem is not null)
        {
            return AppResponses.Failure<GradingImageFile>(problem);
        }

        var batch = (await sender.Send(new GetScriptsForGradingQuery(grade!.BatchId, [grade.ScriptId]), cancellationToken).ConfigureAwait(false)).Data;
        var script = batch is { Scripts.Count: > 0 } ? batch.Scripts[0] : null;
        var page = script is null ? null : await pageSource.LoadPageAsync(script, request.PageNumber, cancellationToken).ConfigureAwait(false);

        return page is null
            ? AppResponses.NotFound<GradingImageFile>("Page image not found.")
            : AppResponses.Success(new GradingImageFile(page.Png.ToArray(), "image/png", $"page-{request.PageNumber:D3}.png"));
    }

    public Task<AppResponse<ScriptGradeSummaryResponse>> Handle(RegradeScriptCommand request, CancellationToken cancellationToken)
    {
        return GradingOutcome.RunAsync(async () =>
        {
            var (grade, _, problem) = await GradingViews.LoadGradeAsync(unit, sender, blinding, request.Actor, request.ScriptGradeId, cancellationToken)
                .ConfigureAwait(false);

            if (problem is not null)
            {
                return AppResponses.Failure<ScriptGradeSummaryResponse>(problem);
            }

            var pending = await unit.ScriptGrades.AnyAsync(item => item.RunId == grade!.RunId && item.ScriptId == grade.ScriptId
                && item.Status == ScriptGradeStatus.Pending, cancellationToken).ConfigureAwait(false);

            if (pending)
            {
                return AppResponses.Failure<ScriptGradeSummaryResponse>("This script is already queued for grading.");
            }

            var run = await unit.Runs.LoadAsync(grade!.RunId, cancellationToken).ConfigureAwait(false)
                ?? throw new InvalidOperationException("The grade's run is missing.");

            var batch = (await sender.Send(new GetScriptsForGradingQuery(grade.BatchId, [grade.ScriptId]), cancellationToken).ConfigureAwait(false)).Data;
            var script = batch is { Scripts.Count: > 0 } ? batch.Scripts[0] : null;

            if (script is null)
            {
                return AppResponses.Failure<ScriptGradeSummaryResponse>("The script is no longer ready for grading.");
            }

            run.Reopen();
            var regrade = ScriptGrade.Create(run.Id, run.BatchId, run.ExamId, run.CourseOfferingId, script.ScriptId, script.StudentId,
                script.RegistrationNumber, run.SchemeVersion, script.PageCount, clock.GetUtcNow());

            await unit.ScriptGrades.CreateAsync(regrade, cancellationToken).ConfigureAwait(false);
            await unit.CompleteAsync(cancellationToken).ConfigureAwait(false);
            var names = await GradingViews.StudentNamesAsync(sender, run.CourseOfferingId, cancellationToken).ConfigureAwait(false);
            return AppResponses.Success("Script queued for grading.", GradingViews.ToSummary(GradingViews.ToRow(regrade), names));
        });
    }
}
