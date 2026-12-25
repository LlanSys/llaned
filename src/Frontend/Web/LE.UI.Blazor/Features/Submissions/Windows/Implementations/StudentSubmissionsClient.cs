using System.Net.Http.Headers;
using LE.SharedKernel.Dtos.Common;
using LE.SharedKernel.Features.AcademicRegistry.Common.Dtos;
using LE.SharedKernel.Features.Submissions.Marks.Dtos;
using LE.SharedKernel.Features.Submissions.Windows.Dtos;
using LE.UI.Blazor.Configuration;
using LE.UI.Blazor.Features.Shared.BackendApi;
using LE.UI.Blazor.Features.Shared.BackendApi.Contracts.Interfaces;
using LE.UI.Rcl.Features.Submissions.Windows.Services;
using Microsoft.Extensions.Options;

namespace LE.UI.Blazor.Features.Submissions.Windows.Implementations;

internal sealed class StudentSubmissionsClient(IBackendApiClient api, IOptions<BackendApiSettings> settings) : IStudentSubmissionsClient
{
    private const string Unavailable = "The submissions service is unavailable. Please try again.";
    private readonly string _root = EndpointFormatter.Format(settings.Value.Endpoints.Submissions.Root, settings.Value.Version).TrimEnd('/');

    public Task<AppResponse<AcademicPage<StudentWindowResponse>>> GetWindowsAsync(int page, int pageSize, CancellationToken ct = default)
    {
        return api.SendAsync<AcademicPage<StudentWindowResponse>>(HttpMethod.Get, Path("windows") + PagedQuery.For(page, pageSize), cancellationToken: ct);
    }

    public Task<AppResponse<StudentWindowDetailResponse>> GetWindowAsync(Guid windowId, CancellationToken ct = default)
    {
        return api.SendAsync<StudentWindowDetailResponse>(HttpMethod.Get, Path($"windows/{windowId:D}"), cancellationToken: ct);
    }

    public Task<AppResponse<FileContentResponse>> DownloadBookletAsync(Guid windowId, CancellationToken ct = default)
    {
        return api.SendFileAsync(Path($"windows/{windowId:D}/booklet"), unavailableMessage: Unavailable, cancellationToken: ct);
    }

    public async Task<AppResponse<StudentReceiptResponse>> UploadScriptAsync(Guid windowId, Stream content, string fileName, CancellationToken ct = default)
    {
        using var form = new MultipartFormDataContent();
        using var file = new StreamContent(content);
        file.Headers.ContentType = new MediaTypeHeaderValue("application/pdf");
        form.Add(file, "File", fileName);
        return await api.SendMultipartAsync<StudentReceiptResponse>(Path($"windows/{windowId:D}/script"), form, unavailableMessage: Unavailable,
            cancellationToken: ct).ConfigureAwait(false);
    }

    public Task<AppResponse<IReadOnlyList<StudentMarkResponse>>> GetMarksAsync(CancellationToken ct = default)
    {
        return api.SendAsync<IReadOnlyList<StudentMarkResponse>>(HttpMethod.Get, Path("marks"), cancellationToken: ct);
    }

    public Task<AppResponse<StudentMarkDetailResponse>> GetMarkAsync(Guid id, CancellationToken ct = default)
    {
        return api.SendAsync<StudentMarkDetailResponse>(HttpMethod.Get, Path($"marks/{id:D}"), cancellationToken: ct);
    }

    private string Path(string relative)
    {
        return _root + "/" + relative;
    }
}
