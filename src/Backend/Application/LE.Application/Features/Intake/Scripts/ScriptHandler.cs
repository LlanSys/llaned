using LE.Application.Features.Intake.Common;
using LE.Application.Features.Intake.Contracts;
using LE.Domain.Features.Intake.Batches.Entities;
using LE.Domain.Features.Intake.Contracts;
using LE.Domain.Features.Intake.Scripts.Entities;
using LE.SharedKernel.Dtos.Common;
using LE.SharedKernel.Features.Intake.Scripts.Dtos;
using MediatR;

namespace LE.Application.Features.Intake.Scripts;

/// <summary>Script reads, removal while the batch is open, reprocessing and page images.</summary>
internal sealed class ScriptHandler(IIntakeUnitOfWork unit, ISender sender, IIntakeScriptStorage storage, TimeProvider clock)
    : IRequestHandler<GetScriptQuery, AppResponse<ScriptDetailResponse>>,
        IRequestHandler<DeleteScriptCommand, AppResponse<bool>>,
        IRequestHandler<ReprocessScriptCommand, AppResponse<ScriptDetailResponse>>,
        IRequestHandler<GetScriptPageImageQuery, AppResponse<IntakeImageFile>>
{
    private const string NotFound = "Script not found.";

    public async Task<AppResponse<ScriptDetailResponse>> Handle(GetScriptQuery request, CancellationToken cancellationToken)
    {
        var (script, batch, problem) = await LoadAsync(request.Actor, request.ScriptId, cancellationToken).ConfigureAwait(false);

        if (problem is not null)
        {
            return AppResponses.Failure<ScriptDetailResponse>(problem);
        }

        return AppResponses.Success(await IntakeViews.ScriptDetailAsync(sender, script!, batch!, request.Actor, cancellationToken).ConfigureAwait(false));
    }

    public Task<AppResponse<bool>> Handle(DeleteScriptCommand request, CancellationToken cancellationToken)
    {
        return IntakeOutcome.RunAsync(async () =>
        {
            var (script, batch, problem) = await LoadAsync(request.Actor, request.ScriptId, cancellationToken).ConfigureAwait(false);

            if (problem is not null || script!.BatchId != request.BatchId)
            {
                return AppResponses.Failure<bool>(problem ?? AppError.NotFound(NotFound));
            }

            batch!.EnsureAcceptsUploads();
            var keys = script.Pages.Where(page => page.ImageKey is not null).Select(page => page.ImageKey!).Append(script.StorageKey).ToList();
            await unit.Scripts.DeleteAsync(script.Id, cancellationToken).ConfigureAwait(false);
            await unit.CompleteAsync(cancellationToken).ConfigureAwait(false);

            foreach (var key in keys)
            {
                // The record is gone; a failed blob delete leaves only an unreachable private object.
                await storage.DeleteAsync(key, CancellationToken.None).ConfigureAwait(false);
            }

            return AppResponses.Success("Script removed.", true);
        });
    }

    public Task<AppResponse<ScriptDetailResponse>> Handle(ReprocessScriptCommand request, CancellationToken cancellationToken)
    {
        return IntakeOutcome.RunAsync(async () =>
        {
            var (script, batch, problem) = await LoadAsync(request.Actor, request.ScriptId, cancellationToken).ConfigureAwait(false);

            if (problem is not null)
            {
                return AppResponses.Failure<ScriptDetailResponse>(problem);
            }

            var now = clock.GetUtcNow();
            script!.Reprocess(request.Actor.UserId, now);
            await IntakeBatchProgress.RefreshAsync(unit, script, now, cancellationToken).ConfigureAwait(false);
            await unit.CompleteAsync(cancellationToken).ConfigureAwait(false);
            await unit.PublishCommittedEventsAsync(cancellationToken).ConfigureAwait(false);
            var detail = await IntakeViews.ScriptDetailAsync(sender, script, batch!, request.Actor, cancellationToken).ConfigureAwait(false);
            return AppResponses.Success("The script will be processed again.", detail);
        });
    }

    public async Task<AppResponse<IntakeImageFile>> Handle(GetScriptPageImageQuery request, CancellationToken cancellationToken)
    {
        var (script, _, problem) = await LoadAsync(request.Actor, request.ScriptId, cancellationToken).ConfigureAwait(false);

        if (problem is not null)
        {
            return AppResponses.Failure<IntakeImageFile>(problem);
        }

        var page = script!.Pages.FirstOrDefault(item => item.PageNumber == request.PageNumber);

        if (page?.ImageKey is null)
        {
            return AppResponses.NotFound<IntakeImageFile>("Page image not found.");
        }

        var content = await storage.OpenAsync(page.ImageKey, cancellationToken).ConfigureAwait(false);

        if (content is null)
        {
            return AppResponses.NotFound<IntakeImageFile>("Page image not found.");
        }

        await using var lifetime = content.ConfigureAwait(false);
        using var buffer = new MemoryStream();
        await content.CopyToAsync(buffer, cancellationToken).ConfigureAwait(false);
        return AppResponses.Success(new IntakeImageFile(buffer.ToArray(), "image/png", $"page-{page.PageNumber}.png"));
    }

    private async Task<(Script? Script, IntakeBatch? Batch, AppError? Problem)> LoadAsync(IntakeActor actor, Guid scriptId, CancellationToken cancellationToken)
    {
        var script = await unit.Scripts.LoadAsync(scriptId, cancellationToken).ConfigureAwait(false);

        if (script is null)
        {
            return (null, null, AppError.NotFound(NotFound));
        }

        var (batch, _, problem) = await IntakeViews.LoadBatchAsync(unit, sender, actor, script.BatchId, cancellationToken).ConfigureAwait(false);
        return problem is null ? (script, batch, null) : (null, null, AppError.NotFound(NotFound));
    }
}
