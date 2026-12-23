using System.Net.Http.Headers;
using LE.SharedKernel.Dtos.Common;
using LE.SharedKernel.Features.AcademicRegistry.Common.Dtos;
using LE.SharedKernel.Features.Intake.Batches.Dtos;
using LE.SharedKernel.Features.Intake.Exceptions.Dtos;
using LE.SharedKernel.Features.Intake.Scripts.Dtos;
using LE.UI.Blazor.Configuration;
using LE.UI.Blazor.Features.Shared.BackendApi;
using LE.UI.Blazor.Features.Shared.BackendApi.Contracts.Interfaces;
using LE.UI.Rcl.Features.Intake.Batches.Services;
using Microsoft.Extensions.Options;

namespace LE.UI.Blazor.Features.Intake.Batches.Implementations;

internal sealed class IntakeClient(IBackendApiClient api, IOptions<BackendApiSettings> settings) : IIntakeClient
{
    private const string Unavailable = "The intake service is unavailable. Please try again.";
    private readonly string _root = EndpointFormatter.Format(settings.Value.Endpoints.Intake.Root, settings.Value.Version).TrimEnd('/');

    public Task<AppResponse<AcademicPage<BatchSummaryResponse>>> GetBatchesAsync(string? status, int page, int pageSize, CancellationToken ct = default)
    {
        var query = PagedQuery.For(page, pageSize, ("status", status));
        return api.SendAsync<AcademicPage<BatchSummaryResponse>>(HttpMethod.Get, Path("batches") + query, cancellationToken: ct);
    }

    public Task<AppResponse<BatchDetailResponse>> GetBatchAsync(Guid id, CancellationToken ct = default)
    {
        return api.SendAsync<BatchDetailResponse>(HttpMethod.Get, Path($"batches/{id:D}"), cancellationToken: ct);
    }

    public Task<AppResponse<AcademicPage<IntakeExamOptionResponse>>> GetExamsAsync(string? search, int page, int pageSize, CancellationToken ct = default)
    {
        var query = PagedQuery.For(page, pageSize, ("search", search));
        return api.SendAsync<AcademicPage<IntakeExamOptionResponse>>(HttpMethod.Get, Path("batches/exams") + query, cancellationToken: ct);
    }

    public Task<AppResponse<BatchDetailResponse>> CreateBatchAsync(CreateBatchRequest request, CancellationToken ct = default)
    {
        return api.SendAsync<BatchDetailResponse>(HttpMethod.Post, Path("batches"), request, cancellationToken: ct);
    }

    public Task<AppResponse<BatchDetailResponse>> SubmitBatchAsync(Guid id, CancellationToken ct = default)
    {
        return api.SendAsync<BatchDetailResponse>(HttpMethod.Post, Path($"batches/{id:D}/submit"), cancellationToken: ct);
    }

    public Task<AppResponse<BatchDetailResponse>> ExtendWindowAsync(Guid id, ExtendWindowRequest request, CancellationToken ct = default)
    {
        return api.SendAsync<BatchDetailResponse>(HttpMethod.Post, Path($"batches/{id:D}/window/extend"), request, cancellationToken: ct);
    }

    public Task<AppResponse<BatchDetailResponse>> CloseWindowAsync(Guid id, CancellationToken ct = default)
    {
        return api.SendAsync<BatchDetailResponse>(HttpMethod.Post, Path($"batches/{id:D}/window/close"), cancellationToken: ct);
    }

    public async Task<AppResponse<ScriptSummaryResponse>> UploadScriptAsync(Guid batchId, Stream content, string fileName, string? registrationNumber,
        CancellationToken ct = default)
    {
        using var form = new MultipartFormDataContent();
        using var file = new StreamContent(content);
        using var number = new StringContent(registrationNumber?.Trim() ?? string.Empty);
        file.Headers.ContentType = new MediaTypeHeaderValue("application/pdf");
        form.Add(file, "File", fileName);

        if (!string.IsNullOrWhiteSpace(registrationNumber))
        {
            form.Add(number, "RegistrationNumber");
        }

        return await api.SendMultipartAsync<ScriptSummaryResponse>(Path($"batches/{batchId:D}/scripts"), form, unavailableMessage: Unavailable,
            cancellationToken: ct).ConfigureAwait(false);
    }

    public Task<AppResponse<bool>> DeleteScriptAsync(Guid batchId, Guid scriptId, CancellationToken ct = default)
    {
        return api.SendAsync<bool>(HttpMethod.Delete, Path($"batches/{batchId:D}/scripts/{scriptId:D}"), cancellationToken: ct);
    }

    public Task<AppResponse<ScriptDetailResponse>> GetScriptAsync(Guid id, CancellationToken ct = default)
    {
        return api.SendAsync<ScriptDetailResponse>(HttpMethod.Get, Path($"scripts/{id:D}"), cancellationToken: ct);
    }

    public Task<AppResponse<ScriptDetailResponse>> ReprocessScriptAsync(Guid id, CancellationToken ct = default)
    {
        return api.SendAsync<ScriptDetailResponse>(HttpMethod.Post, Path($"scripts/{id:D}/reprocess"), cancellationToken: ct);
    }

    public Task<AppResponse<FileContentResponse>> GetPageImageAsync(Guid scriptId, int page, CancellationToken ct = default)
    {
        return api.SendFileAsync(Path($"scripts/{scriptId:D}/pages/{page}/image"), unavailableMessage: Unavailable, cancellationToken: ct);
    }

    public Task<AppResponse<AcademicPage<ExceptionQueueItemResponse>>> GetExceptionsAsync(Guid? batchId, string? status, int page, int pageSize, CancellationToken ct = default)
    {
        var query = PagedQuery.For(page, pageSize, ("status", status));
        var path = batchId is { } id ? $"batches/{id:D}/exceptions" : "exceptions";
        return api.SendAsync<AcademicPage<ExceptionQueueItemResponse>>(HttpMethod.Get, Path(path) + query, cancellationToken: ct);
    }

    public Task<AppResponse<ScriptDetailResponse>> ResolveExceptionAsync(Guid exceptionId, ResolveExceptionRequest request, CancellationToken ct = default)
    {
        return api.SendAsync<ScriptDetailResponse>(HttpMethod.Post, Path($"exceptions/{exceptionId:D}/resolve"), request, cancellationToken: ct);
    }

    private string Path(string relative)
    {
        return _root + "/" + relative;
    }
}
