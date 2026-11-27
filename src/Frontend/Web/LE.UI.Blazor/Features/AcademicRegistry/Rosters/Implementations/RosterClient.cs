using System.Net.Http.Headers;
using LE.SharedKernel.Dtos.Common;
using LE.SharedKernel.Features.AcademicRegistry.Common.Dtos;
using LE.SharedKernel.Features.AcademicRegistry.Rosters;
using LE.SharedKernel.Features.AcademicRegistry.Rosters.Dtos;
using LE.UI.Blazor.Features.AcademicRegistry.Common;
using LE.UI.Blazor.Features.Shared.BackendApi.Contracts.Interfaces;
using LE.UI.Rcl.Features.AcademicRegistry.Rosters.Services;

namespace LE.UI.Blazor.Features.AcademicRegistry.Rosters.Implementations;

internal sealed class RosterClient(IBackendApiClient api, AcademicRegistryEndpoints endpoints) : IRosterClient
{
    public Task<AppResponse<AcademicPage<RosterEntryResponse>>> GetRosterAsync(Guid offeringId, AcademicListQuery query, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(query);
        return api.SendAsync<AcademicPage<RosterEntryResponse>>(HttpMethod.Get, Roster(offeringId) + query.ToQueryString(), cancellationToken: ct);
    }

    public Task<AppResponse<RosterEntryResponse>> EnrollAsync(Guid offeringId, EnrollStudentRequest request, CancellationToken ct = default)
    {
        return api.SendAsync<RosterEntryResponse>(HttpMethod.Post, Roster(offeringId) + "/students", request, cancellationToken: ct);
    }

    public Task<AppResponse<bool>> WithdrawAsync(Guid offeringId, Guid studentId, CancellationToken ct = default)
    {
        return api.SendAsync<bool>(HttpMethod.Delete, $"{Roster(offeringId)}/students/{studentId:D}", cancellationToken: ct);
    }

    public async Task<AppResponse<RosterImportReport>> ImportAsync(Guid offeringId, Stream content, string fileName, CancellationToken ct = default)
    {
        using var form = new MultipartFormDataContent();
        using var file = new StreamContent(content);
        file.Headers.ContentType = new MediaTypeHeaderValue(RosterCsvFormat.ContentType);
        form.Add(file, "File", fileName);
        return await api.SendMultipartAsync<RosterImportReport>(Roster(offeringId) + "/import", form,
            unavailableMessage: "The roster service is unavailable. Please try again.", cancellationToken: ct).ConfigureAwait(false);
    }

    public Task<AppResponse<IReadOnlyList<RosterImportSummaryResponse>>> GetImportsAsync(Guid offeringId, CancellationToken ct = default)
    {
        return api.SendAsync<IReadOnlyList<RosterImportSummaryResponse>>(HttpMethod.Get, Roster(offeringId) + "/imports", cancellationToken: ct);
    }

    private string Roster(Guid offeringId)
    {
        return endpoints.Path($"offerings/{offeringId:D}/roster");
    }
}
