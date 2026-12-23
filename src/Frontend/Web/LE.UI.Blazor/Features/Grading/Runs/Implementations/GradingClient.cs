using LE.SharedKernel.Dtos.Common;
using LE.SharedKernel.Features.AcademicRegistry.Common.Dtos;
using LE.SharedKernel.Features.Grading.Runs.Dtos;
using LE.SharedKernel.Features.Grading.Scripts.Dtos;
using LE.UI.Blazor.Configuration;
using LE.UI.Blazor.Features.Shared.BackendApi;
using LE.UI.Blazor.Features.Shared.BackendApi.Contracts.Interfaces;
using LE.UI.Rcl.Features.Grading.Runs.Services;
using Microsoft.Extensions.Options;

namespace LE.UI.Blazor.Features.Grading.Runs.Implementations;

internal sealed class GradingClient(IBackendApiClient api, IOptions<BackendApiSettings> settings) : IGradingClient
{
    private const string Unavailable = "The grading service is unavailable. Please try again.";
    private readonly string _root = EndpointFormatter.Format(settings.Value.Endpoints.Grading.Root, settings.Value.Version).TrimEnd('/');

    public Task<AppResponse<AcademicPage<GradingRunSummaryResponse>>> GetRunsAsync(string? status, int page, int pageSize, CancellationToken ct = default)
    {
        var query = PagedQuery.For(page, pageSize, ("status", status));
        return api.SendAsync<AcademicPage<GradingRunSummaryResponse>>(HttpMethod.Get, Path("runs") + query, cancellationToken: ct);
    }

    public Task<AppResponse<GradingRunDetailResponse>> GetRunAsync(Guid id, CancellationToken ct = default)
    {
        return api.SendAsync<GradingRunDetailResponse>(HttpMethod.Get, Path($"runs/{id:D}"), cancellationToken: ct);
    }

    public Task<AppResponse<AcademicPage<GradableBatchResponse>>> GetGradableBatchesAsync(string? search, int page, int pageSize, CancellationToken ct = default)
    {
        var query = PagedQuery.For(page, pageSize, ("search", search));
        return api.SendAsync<AcademicPage<GradableBatchResponse>>(HttpMethod.Get, Path("runs/batches") + query, cancellationToken: ct);
    }

    public Task<AppResponse<GradingRunDetailResponse>> StartRunAsync(StartGradingRunRequest request, CancellationToken ct = default)
    {
        return api.SendAsync<GradingRunDetailResponse>(HttpMethod.Post, Path("runs"), request, cancellationToken: ct);
    }

    public Task<AppResponse<GradingRunDetailResponse>> CancelRunAsync(Guid id, CancellationToken ct = default)
    {
        return api.SendAsync<GradingRunDetailResponse>(HttpMethod.Post, Path($"runs/{id:D}/cancel"), cancellationToken: ct);
    }

    public Task<AppResponse<GradingRunDetailResponse>> ResumeRunAsync(Guid id, CancellationToken ct = default)
    {
        return api.SendAsync<GradingRunDetailResponse>(HttpMethod.Post, Path($"runs/{id:D}/resume"), cancellationToken: ct);
    }

    public Task<AppResponse<ScriptGradeDetailResponse>> GetScriptGradeAsync(Guid id, CancellationToken ct = default)
    {
        return api.SendAsync<ScriptGradeDetailResponse>(HttpMethod.Get, Path($"scripts/{id:D}"), cancellationToken: ct);
    }

    public Task<AppResponse<IReadOnlyList<ScriptGradeSummaryResponse>>> GetHistoryAsync(Guid scriptId, CancellationToken ct = default)
    {
        return api.SendAsync<IReadOnlyList<ScriptGradeSummaryResponse>>(HttpMethod.Get, Path($"scripts/history/{scriptId:D}"), cancellationToken: ct);
    }

    public Task<AppResponse<ScriptGradeSummaryResponse>> RegradeAsync(Guid scriptGradeId, CancellationToken ct = default)
    {
        return api.SendAsync<ScriptGradeSummaryResponse>(HttpMethod.Post, Path($"scripts/{scriptGradeId:D}/regrade"), cancellationToken: ct);
    }

    public Task<AppResponse<FileContentResponse>> GetPageImageAsync(Guid scriptGradeId, int page, CancellationToken ct = default)
    {
        return api.SendFileAsync(Path($"scripts/{scriptGradeId:D}/pages/{page}/image"), unavailableMessage: Unavailable, cancellationToken: ct);
    }

    private string Path(string relative)
    {
        return _root + "/" + relative;
    }
}
