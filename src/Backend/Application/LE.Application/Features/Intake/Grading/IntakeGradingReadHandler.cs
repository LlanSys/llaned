using LE.Domain.Features.Intake.Batches.Entities;
using LE.Domain.Features.Intake.Batches.Enums;
using LE.Domain.Features.Intake.Contracts;
using LE.Domain.Features.Intake.Scripts.Enums;
using LE.SharedKernel.Dtos.Common;
using LE.SharedKernel.Features.Intake.Scripts.Dtos;
using MediatR;

namespace LE.Application.Features.Intake.Grading;

/// <summary>Serves the named reads of ready batches and their scripts that Grading uses.</summary>
internal sealed class IntakeGradingReadHandler(IIntakeUnitOfWork unit)
    : IRequestHandler<GetScriptsForGradingQuery, AppResponse<BatchForGrading>>,
        IRequestHandler<GetReadyBatchesForGradingQuery, AppResponse<IReadOnlyList<BatchForGrading>>>,
        IRequestHandler<GetLateScriptsForGradingQuery, AppResponse<IReadOnlyList<Guid>>>
{
    public async Task<AppResponse<IReadOnlyList<Guid>>> Handle(GetLateScriptsForGradingQuery request, CancellationToken cancellationToken)
    {
        IReadOnlyList<Guid> late = await unit.Scripts.ListAsync(query => query.Where(script => script.BatchId == request.BatchId && script.IsLate)
            .Select(script => script.Id), cancellationToken).ConfigureAwait(false);

        return AppResponses.Success(late);
    }

    public async Task<AppResponse<BatchForGrading>> Handle(GetScriptsForGradingQuery request, CancellationToken cancellationToken)
    {
        var batch = await unit.Batches.LoadAsync(request.BatchId, cancellationToken).ConfigureAwait(false);

        if (batch is null)
        {
            return AppResponses.NotFound<BatchForGrading>("Batch not found.");
        }

        var scriptIds = request.ScriptIds?.Distinct().ToList();
        var scripts = await unit.Scripts.ListAsync(query =>
        {
            var ready = query.Where(script => script.BatchId == batch.Id && script.Status == ScriptStatus.Ready && script.StudentId != null);
            return (scriptIds is null ? ready : ready.Where(script => scriptIds.Contains(script.Id)))
                .OrderBy(script => script.UploadedAt).ThenBy(script => script.Id)
                .Select(script => new ScriptForGrading(script.Id, script.StudentId!.Value, script.RegistrationNumber, script.PageCount,
                    script.StorageKey, script.Sha256, script.SizeBytes, script.Extractor,
                    script.Pages.OrderBy(page => page.PageNumber).Select(page => new ScriptPageForGrading(page.PageNumber, page.ImageKey)).ToList(),
                    script.Answers.OrderBy(answer => answer.CreatedAt).ThenBy(answer => answer.Id)
                        .Select(answer => new TranscribedAnswerResponse(answer.Id, answer.QuestionId, answer.PartId, answer.Label, answer.Text,
                            answer.Confidence, answer.Extractor, answer.PageRefs, answer.IsVerified, answer.IsCorrected)).ToList()));
        }, cancellationToken).ConfigureAwait(false);

        return AppResponses.Success(Map(batch, scripts.Count, scripts));
    }

    public async Task<AppResponse<IReadOnlyList<BatchForGrading>>> Handle(GetReadyBatchesForGradingQuery request, CancellationToken cancellationToken)
    {
        var offeringIds = request.OfferingIds?.Distinct().ToList();
        var batches = await unit.Batches.ListAsync(query =>
        {
            var ready = query.Where(batch => batch.Status == IntakeBatchStatus.ReadyForGrading);
            return (offeringIds is null ? ready : ready.Where(batch => offeringIds.Contains(batch.CourseOfferingId)))
                .OrderByDescending(batch => batch.ReadyAt).ThenBy(batch => batch.Id).Take(500);
        }, cancellationToken).ConfigureAwait(false);

        var batchIds = batches.Select(batch => batch.Id).ToList();
        var counts = (await unit.Scripts.ListAsync(query => query
                .Where(script => batchIds.Contains(script.BatchId) && script.Status == ScriptStatus.Ready && script.StudentId != null)
                .GroupBy(script => script.BatchId)
                .Select(group => new BatchCount(group.Key, group.Count())), cancellationToken).ConfigureAwait(false))
            .ToDictionary(item => item.BatchId, item => item.Count);

        IReadOnlyList<BatchForGrading> result = batches.Select(batch => Map(batch, counts.GetValueOrDefault(batch.Id), [])).ToList();
        return AppResponses.Success(result);
    }

    private static BatchForGrading Map(IntakeBatch batch, int readyScripts, IReadOnlyList<ScriptForGrading> scripts)
    {
        return new BatchForGrading(batch.Id, batch.ExamId, batch.CourseOfferingId, batch.TermId, batch.SchemeVersion, batch.Status.ToString(),
            batch.ReadyAt, readyScripts, scripts);
    }

    private sealed record BatchCount(Guid BatchId, int Count);
}
