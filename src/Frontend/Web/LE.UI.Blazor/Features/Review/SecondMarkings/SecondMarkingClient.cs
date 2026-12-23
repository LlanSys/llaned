using LE.SharedKernel.Dtos.Common;
using LE.SharedKernel.Features.Review.Batches.Dtos;
using LE.SharedKernel.Features.Review.Common.Dtos;
using LE.SharedKernel.Features.Review.SecondMarkings.Dtos;
using LE.UI.Blazor.Configuration;
using LE.UI.Blazor.Features.Shared.BackendApi;
using LE.UI.Blazor.Features.Shared.BackendApi.Contracts.Interfaces;
using LE.UI.Rcl.Features.Review.SecondMarkings.Services;
using Microsoft.Extensions.Options;

namespace LE.UI.Blazor.Features.Review.SecondMarkings;

internal sealed class SecondMarkingClient(IBackendApiClient api, IOptions<BackendApiSettings> settings) : ISecondMarkingClient
{
    private readonly string _root = EndpointFormatter.Format(settings.Value.Endpoints.Review.Root, settings.Value.Version).TrimEnd('/');

    public Task<AppResponse<IReadOnlyList<SecondMarkerCandidateResponse>>> GetCandidatesAsync(Guid batchId, CancellationToken ct = default)
    {
        return api.SendAsync<IReadOnlyList<SecondMarkerCandidateResponse>>(HttpMethod.Get, Batch(batchId) + "/markers", cancellationToken: ct);
    }

    public Task<AppResponse<ReviewBatchDetailResponse>> PlanAsync(Guid batchId, PlanSecondMarkingRequest request, CancellationToken ct = default)
    {
        return api.SendAsync<ReviewBatchDetailResponse>(HttpMethod.Put, Batch(batchId), request, cancellationToken: ct);
    }

    public Task<AppResponse<SecondMarkingDetailResponse>> GetAsync(Guid scriptId, CancellationToken ct = default)
    {
        return api.SendAsync<SecondMarkingDetailResponse>(HttpMethod.Get, Script(scriptId), cancellationToken: ct);
    }

    public Task<AppResponse<SecondMarkingDetailResponse>> SaveMarkAsync(Guid scriptId, Guid answerId, SaveSecondMarkRequest request, CancellationToken ct = default)
    {
        return api.SendAsync<SecondMarkingDetailResponse>(HttpMethod.Put, Script(scriptId) + $"/answers/{answerId:D}", request, cancellationToken: ct);
    }

    public Task<AppResponse<SecondMarkingDetailResponse>> FinishAsync(Guid scriptId, string rowVersion, CancellationToken ct = default)
    {
        return PostAsync(scriptId, "finish", new ReviewChangeRequest { RowVersion = rowVersion }, ct);
    }

    public Task<AppResponse<SecondMarkingDetailResponse>> ProposeAsync(Guid scriptId, SettleMarksRequest request, CancellationToken ct = default)
    {
        return PostAsync(scriptId, "propose", request, ct);
    }

    public Task<AppResponse<SecondMarkingDetailResponse>> AcceptAsync(Guid scriptId, string rowVersion, CancellationToken ct = default)
    {
        return PostAsync(scriptId, "accept", new ReviewChangeRequest { RowVersion = rowVersion }, ct);
    }

    public Task<AppResponse<SecondMarkingDetailResponse>> SendToThirdMarkerAsync(Guid scriptId, string reason, string rowVersion, CancellationToken ct = default)
    {
        return PostAsync(scriptId, "third-marker", new ReviewCommentRequest { Comment = reason, RowVersion = rowVersion }, ct);
    }

    public Task<AppResponse<SecondMarkingDetailResponse>> DecideAsync(Guid scriptId, SettleMarksRequest request, CancellationToken ct = default)
    {
        return PostAsync(scriptId, "decide", request, ct);
    }

    private Task<AppResponse<SecondMarkingDetailResponse>> PostAsync(Guid scriptId, string action, object body, CancellationToken ct)
    {
        return api.SendAsync<SecondMarkingDetailResponse>(HttpMethod.Post, Script(scriptId) + "/" + action, body, cancellationToken: ct);
    }

    private string Batch(Guid id)
    {
        return $"{_root}/batches/{id:D}/second-marking";
    }

    private string Script(Guid id)
    {
        return $"{_root}/scripts/{id:D}/second-marking";
    }
}
