using LE.SharedKernel.Dtos.Common;
using LE.SharedKernel.Features.Review.Batches.Dtos;
using LE.SharedKernel.Features.Review.Offline;
using LE.SharedKernel.Features.Review.Scripts.Dtos;
using LE.UI.Rcl.Features.Review.Common.Services;
using LE.UI.Rcl.Features.Review.Offline.Model;

namespace LE.UI.Blazor.Client.Features.Review.Offline;

/// <summary>
/// The review screens' client in the offline app: batches and scripts come from the encrypted store, and saving a mark
/// or approving a script queues the change to sync. Steps that stay online answer that they are not available here.
/// </summary>
internal sealed class LocalReviewClient(OfflineMarkingService offline) : IReviewClient
{
    private const string OnlineOnly = "This step is only available online, on the Review page.";
    private const string NotHere = "This is not on this device.";

    public async Task<AppResponse<IReadOnlyList<ReviewBatchSummaryResponse>>> GetBatchesAsync(CancellationToken ct = default)
    {
        var batches = new List<ReviewBatchSummaryResponse>();

        foreach (var summary in await offline.GetBatchesAsync().ConfigureAwait(false))
        {
            if (await offline.BatchViewAsync(summary.BatchReviewId).ConfigureAwait(false) is { } view)
            {
                batches.Add(view.Batch.Summary);
            }
        }

        return AppResponses.Success<IReadOnlyList<ReviewBatchSummaryResponse>>(batches);
    }

    public async Task<AppResponse<ReviewBatchDetailResponse>> GetBatchAsync(Guid id, CancellationToken ct = default)
    {
        return await offline.BatchViewAsync(id).ConfigureAwait(false) is { } view
            ? AppResponses.Success(view.Batch)
            : AppResponses.NotFound<ReviewBatchDetailResponse>(NotHere);
    }

    public Task<AppResponse<ReviewHistoryResponse>> GetHistoryAsync(Guid id, int page, int pageSize, CancellationToken ct = default)
    {
        return Online<ReviewHistoryResponse>();
    }

    public Task<AppResponse<BulkApproveResponse>> ApproveUnflaggedAsync(Guid id, CancellationToken ct = default)
    {
        return Online<BulkApproveResponse>();
    }

    public Task<AppResponse<ReviewBatchDetailResponse>> SubmitAsync(Guid id, string rowVersion, CancellationToken ct = default)
    {
        return Online<ReviewBatchDetailResponse>();
    }

    public Task<AppResponse<ReviewBatchDetailResponse>> AddToSampleAsync(Guid id, AddToSampleRequest request, CancellationToken ct = default)
    {
        return Online<ReviewBatchDetailResponse>();
    }

    public Task<AppResponse<ReviewBatchDetailResponse>> RecordVerdictAsync(Guid id, RecordVerdictRequest request, CancellationToken ct = default)
    {
        return Online<ReviewBatchDetailResponse>();
    }

    public Task<AppResponse<ReviewBatchDetailResponse>> AcceptAsync(Guid id, string rowVersion, CancellationToken ct = default)
    {
        return Online<ReviewBatchDetailResponse>();
    }

    public Task<AppResponse<ReviewBatchDetailResponse>> ReturnAsync(Guid id, string comment, string rowVersion, CancellationToken ct = default)
    {
        return Online<ReviewBatchDetailResponse>();
    }

    public Task<AppResponse<ReviewBatchDetailResponse>> ReleaseAsync(Guid id, string rowVersion, CancellationToken ct = default)
    {
        return Online<ReviewBatchDetailResponse>();
    }

    public Task<AppResponse<ReviewBatchDetailResponse>> ReopenAsync(Guid id, string reason, string rowVersion, CancellationToken ct = default)
    {
        return Online<ReviewBatchDetailResponse>();
    }

    public async Task<AppResponse<ReviewScriptDetailResponse>> GetScriptAsync(Guid id, CancellationToken ct = default)
    {
        return await offline.ScriptViewAsync(id).ConfigureAwait(false) is { } view
            ? AppResponses.Success(view.Script)
            : AppResponses.NotFound<ReviewScriptDetailResponse>(NotHere);
    }

    public async Task<AppResponse<FileContentResponse>> GetPageImageAsync(Guid id, int page, CancellationToken ct = default)
    {
        var bytes = await offline.PageAsync(id, page).ConfigureAwait(false);
        return bytes is null
            ? AppResponses.NotFound<FileContentResponse>("This page was not downloaded. Sync when you are online to fetch it.")
            : AppResponses.Success(new FileContentResponse(bytes, ImageType(bytes)));
    }

    public Task<AppResponse<ReviewScriptDetailResponse>> SaveAnswerAsync(Guid id, Guid answerId, SaveAnswerRequest request, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        return offline.ChangeAsync(new OfflineChange
        {
            Kind = OfflineMarking.SaveAnswer,
            ScriptId = id,
            AnswerId = answerId,
            Mark = request.Mark,
            InternalReason = request.InternalReason,
            StudentComment = request.StudentComment
        });
    }

    public Task<AppResponse<ReviewScriptDetailResponse>> ApproveScriptAsync(Guid id, string rowVersion, CancellationToken ct = default)
    {
        return offline.ChangeAsync(new OfflineChange { Kind = OfflineMarking.ApproveScript, ScriptId = id });
    }

    public Task<AppResponse<ReviewScriptDetailResponse>> ReopenScriptAsync(Guid id, string rowVersion, CancellationToken ct = default)
    {
        return Online<ReviewScriptDetailResponse>();
    }

    public Task<AppResponse<ReviewScriptDetailResponse>> UseNewGradeAsync(Guid id, string rowVersion, CancellationToken ct = default)
    {
        return Online<ReviewScriptDetailResponse>();
    }

    /// <summary>The page images are stored as the server sent them; the first bytes say which kind.</summary>
    internal static string ImageType(byte[] bytes)
    {
        return bytes switch
        {
            [0xFF, 0xD8, ..] => "image/jpeg",
            [0x47, 0x49, 0x46, ..] => "image/gif",
            [0x52, 0x49, 0x46, 0x46, _, _, _, _, 0x57, 0x45, 0x42, 0x50, ..] => "image/webp",
            _ => "image/png"
        };
    }

    private static Task<AppResponse<T>> Online<T>()
    {
        return Task.FromResult(AppResponses.Failure<T>(OnlineOnly));
    }
}
