using LE.SharedKernel.Dtos.Common;
using LE.SharedKernel.Features.Review.Batches.Dtos;
using LE.SharedKernel.Features.Review.Scripts.Dtos;

namespace LE.UI.Rcl.Features.Review.Common.Services;

/// <summary>Reviewing, moderating and releasing marks. Each host supplies the adapter.</summary>
public interface IReviewClient
{
    Task<AppResponse<IReadOnlyList<ReviewBatchSummaryResponse>>> GetBatchesAsync(CancellationToken ct = default);

    /// <summary>Takes the review's id or the intake batch's id.</summary>
    Task<AppResponse<ReviewBatchDetailResponse>> GetBatchAsync(Guid id, CancellationToken ct = default);

    Task<AppResponse<ReviewHistoryResponse>> GetHistoryAsync(Guid id, int page, int pageSize, CancellationToken ct = default);

    Task<AppResponse<BulkApproveResponse>> ApproveUnflaggedAsync(Guid id, CancellationToken ct = default);

    Task<AppResponse<ReviewBatchDetailResponse>> SubmitAsync(Guid id, string rowVersion, CancellationToken ct = default);

    Task<AppResponse<ReviewBatchDetailResponse>> AddToSampleAsync(Guid id, AddToSampleRequest request, CancellationToken ct = default);

    Task<AppResponse<ReviewBatchDetailResponse>> RecordVerdictAsync(Guid id, RecordVerdictRequest request, CancellationToken ct = default);

    Task<AppResponse<ReviewBatchDetailResponse>> AcceptAsync(Guid id, string rowVersion, CancellationToken ct = default);

    Task<AppResponse<ReviewBatchDetailResponse>> ReturnAsync(Guid id, string comment, string rowVersion, CancellationToken ct = default);

    Task<AppResponse<ReviewBatchDetailResponse>> ReleaseAsync(Guid id, string rowVersion, CancellationToken ct = default);

    Task<AppResponse<ReviewBatchDetailResponse>> ReopenAsync(Guid id, string reason, string rowVersion, CancellationToken ct = default);

    Task<AppResponse<ReviewScriptDetailResponse>> GetScriptAsync(Guid id, CancellationToken ct = default);

    Task<AppResponse<FileContentResponse>> GetPageImageAsync(Guid id, int page, CancellationToken ct = default);

    Task<AppResponse<ReviewScriptDetailResponse>> SaveAnswerAsync(Guid id, Guid answerId, SaveAnswerRequest request, CancellationToken ct = default);

    Task<AppResponse<ReviewScriptDetailResponse>> ApproveScriptAsync(Guid id, string rowVersion, CancellationToken ct = default);

    Task<AppResponse<ReviewScriptDetailResponse>> ReopenScriptAsync(Guid id, string rowVersion, CancellationToken ct = default);

    Task<AppResponse<ReviewScriptDetailResponse>> UseNewGradeAsync(Guid id, string rowVersion, CancellationToken ct = default);
}
