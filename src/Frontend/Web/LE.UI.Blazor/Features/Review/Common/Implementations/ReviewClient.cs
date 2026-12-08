using LE.SharedKernel.Dtos.Common;
using LE.SharedKernel.Features.Review.Batches.Dtos;
using LE.SharedKernel.Features.Review.Common.Dtos;
using LE.SharedKernel.Features.Review.Scripts.Dtos;
using LE.UI.Blazor.Configuration;
using LE.UI.Blazor.Features.Shared.BackendApi;
using LE.UI.Blazor.Features.Shared.BackendApi.Contracts.Interfaces;
using LE.UI.Rcl.Features.Review.Common.Services;
using Microsoft.Extensions.Options;

namespace LE.UI.Blazor.Features.Review.Common.Implementations;

internal sealed class ReviewClient(IBackendApiClient api, IOptions<BackendApiSettings> settings) : IReviewClient
{
    private const string Unavailable = "The page could not be loaded. Please try again.";
    private readonly string _root = EndpointFormatter.Format(settings.Value.Endpoints.Review.Root, settings.Value.Version).TrimEnd('/');

    public Task<AppResponse<IReadOnlyList<ReviewBatchSummaryResponse>>> GetBatchesAsync(CancellationToken ct = default)
    {
        return api.SendAsync<IReadOnlyList<ReviewBatchSummaryResponse>>(HttpMethod.Get, _root + "/batches", cancellationToken: ct);
    }

    public Task<AppResponse<ReviewBatchDetailResponse>> GetBatchAsync(Guid id, CancellationToken ct = default)
    {
        return api.SendAsync<ReviewBatchDetailResponse>(HttpMethod.Get, Batch(id), cancellationToken: ct);
    }

    public Task<AppResponse<ReviewHistoryResponse>> GetHistoryAsync(Guid id, int page, int pageSize, CancellationToken ct = default)
    {
        return api.SendAsync<ReviewHistoryResponse>(HttpMethod.Get, Batch(id) + FormattableString.Invariant($"/history?page={page}&pageSize={pageSize}"),
            cancellationToken: ct);
    }

    public Task<AppResponse<BulkApproveResponse>> ApproveUnflaggedAsync(Guid id, CancellationToken ct = default)
    {
        return api.SendAsync<BulkApproveResponse>(HttpMethod.Post, Batch(id) + "/approve-unflagged", cancellationToken: ct);
    }

    public Task<AppResponse<ReviewBatchDetailResponse>> SubmitAsync(Guid id, string rowVersion, CancellationToken ct = default)
    {
        return PostBatchAsync(id, "submit", new ReviewChangeRequest { RowVersion = rowVersion }, ct);
    }

    public Task<AppResponse<ReviewBatchDetailResponse>> AddToSampleAsync(Guid id, AddToSampleRequest request, CancellationToken ct = default)
    {
        return PostBatchAsync(id, "sample", request, ct);
    }

    public Task<AppResponse<ReviewBatchDetailResponse>> RecordVerdictAsync(Guid id, RecordVerdictRequest request, CancellationToken ct = default)
    {
        return PostBatchAsync(id, "verdict", request, ct);
    }

    public Task<AppResponse<ReviewBatchDetailResponse>> AcceptAsync(Guid id, string rowVersion, CancellationToken ct = default)
    {
        return PostBatchAsync(id, "accept", new ReviewChangeRequest { RowVersion = rowVersion }, ct);
    }

    public Task<AppResponse<ReviewBatchDetailResponse>> ReturnAsync(Guid id, string comment, string rowVersion, CancellationToken ct = default)
    {
        return PostBatchAsync(id, "return", new ReviewCommentRequest { Comment = comment, RowVersion = rowVersion }, ct);
    }

    public Task<AppResponse<ReviewBatchDetailResponse>> ReleaseAsync(Guid id, string rowVersion, CancellationToken ct = default)
    {
        return PostBatchAsync(id, "release", new ReviewChangeRequest { RowVersion = rowVersion }, ct);
    }

    public Task<AppResponse<ReviewBatchDetailResponse>> ReopenAsync(Guid id, string reason, string rowVersion, CancellationToken ct = default)
    {
        return PostBatchAsync(id, "reopen", new ReviewCommentRequest { Comment = reason, RowVersion = rowVersion }, ct);
    }

    public Task<AppResponse<ReviewScriptDetailResponse>> GetScriptAsync(Guid id, CancellationToken ct = default)
    {
        return api.SendAsync<ReviewScriptDetailResponse>(HttpMethod.Get, Script(id), cancellationToken: ct);
    }

    public Task<AppResponse<FileContentResponse>> GetPageImageAsync(Guid id, int page, CancellationToken ct = default)
    {
        return api.SendFileAsync(Script(id) + FormattableString.Invariant($"/pages/{page}/image"), unavailableMessage: Unavailable, cancellationToken: ct);
    }

    public Task<AppResponse<ReviewScriptDetailResponse>> SaveAnswerAsync(Guid id, Guid answerId, SaveAnswerRequest request, CancellationToken ct = default)
    {
        return api.SendAsync<ReviewScriptDetailResponse>(HttpMethod.Put, Script(id) + $"/answers/{answerId:D}", request, cancellationToken: ct);
    }

    public Task<AppResponse<ReviewScriptDetailResponse>> ApproveScriptAsync(Guid id, string rowVersion, CancellationToken ct = default)
    {
        return PostScriptAsync(id, "approve", rowVersion, ct);
    }

    public Task<AppResponse<ReviewScriptDetailResponse>> ReopenScriptAsync(Guid id, string rowVersion, CancellationToken ct = default)
    {
        return PostScriptAsync(id, "reopen", rowVersion, ct);
    }

    public Task<AppResponse<ReviewScriptDetailResponse>> UseNewGradeAsync(Guid id, string rowVersion, CancellationToken ct = default)
    {
        return PostScriptAsync(id, "use-new-grade", rowVersion, ct);
    }

    private Task<AppResponse<ReviewBatchDetailResponse>> PostBatchAsync(Guid id, string action, object body, CancellationToken ct)
    {
        return api.SendAsync<ReviewBatchDetailResponse>(HttpMethod.Post, Batch(id) + "/" + action, body, cancellationToken: ct);
    }

    private Task<AppResponse<ReviewScriptDetailResponse>> PostScriptAsync(Guid id, string action, string rowVersion, CancellationToken ct)
    {
        return api.SendAsync<ReviewScriptDetailResponse>(HttpMethod.Post, Script(id) + "/" + action, new ReviewChangeRequest { RowVersion = rowVersion },
            cancellationToken: ct);
    }

    private string Batch(Guid id)
    {
        return $"{_root}/batches/{id:D}";
    }

    private string Script(Guid id)
    {
        return $"{_root}/scripts/{id:D}";
    }
}
