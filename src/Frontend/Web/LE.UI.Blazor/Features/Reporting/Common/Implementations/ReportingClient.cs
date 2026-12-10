using LE.SharedKernel.Dtos.Common;
using LE.SharedKernel.Features.Reporting.Marksheets.Dtos;
using LE.SharedKernel.Features.Reporting.Reports.Dtos;
using LE.SharedKernel.Features.Reporting.Settings.Dtos;
using LE.UI.Blazor.Configuration;
using LE.UI.Blazor.Features.Shared.BackendApi;
using LE.UI.Blazor.Features.Shared.BackendApi.Contracts.Interfaces;
using LE.UI.Rcl.Features.Reporting.Common.Services;
using Microsoft.Extensions.Options;

namespace LE.UI.Blazor.Features.Reporting.Common.Implementations;

internal sealed class ReportingClient(IBackendApiClient api, IOptions<BackendApiSettings> settings) : IReportingClient
{
    private const string Unavailable = "The file could not be prepared. Please try again.";
    private readonly string _root = EndpointFormatter.Format(settings.Value.Endpoints.Reporting.Root, settings.Value.Version).TrimEnd('/');

    public Task<AppResponse<IReadOnlyList<MarksheetSummaryResponse>>> GetMarksheetsAsync(CancellationToken ct = default)
    {
        return api.SendAsync<IReadOnlyList<MarksheetSummaryResponse>>(HttpMethod.Get, _root + "/marksheets", cancellationToken: ct);
    }

    public Task<AppResponse<MarksheetResponse>> GetMarksheetAsync(Guid offeringId, CancellationToken ct = default)
    {
        return api.SendAsync<MarksheetResponse>(HttpMethod.Get, Marksheet(offeringId), cancellationToken: ct);
    }

    public Task<AppResponse<MarksheetResponse>> IssueAsync(Guid offeringId, string fingerprint, CancellationToken ct = default)
    {
        return api.SendAsync<MarksheetResponse>(HttpMethod.Post, Marksheet(offeringId) + "/issue", new IssueMarksheetRequest { Fingerprint = fingerprint },
            cancellationToken: ct);
    }

    public Task<AppResponse<MarksheetResponse>> SetExamIncludedAsync(Guid offeringId, Guid examId, bool included, CancellationToken ct = default)
    {
        return api.SendAsync<MarksheetResponse>(HttpMethod.Put, Marksheet(offeringId) + $"/exams/{examId:D}", new SetExamIncludedRequest { Included = included },
            cancellationToken: ct);
    }

    public Task<AppResponse<FileContentResponse>> GetFileAsync(Guid offeringId, string format, int? version, CancellationToken ct = default)
    {
        var query = version is null ? string.Empty : FormattableString.Invariant($"?issue={version}");
        return api.SendFileAsync(Marksheet(offeringId) + $"/files/{format}{query}", unavailableMessage: Unavailable, cancellationToken: ct);
    }

    public Task<AppResponse<FileContentResponse>> GetZipAsync(IReadOnlyCollection<Guid> offeringIds, string format, CancellationToken ct = default)
    {
        var query = string.Join('&', offeringIds.Select(id => $"offering={id:D}"));
        return api.SendFileAsync($"{_root}/marksheets/files/{format}?{query}", unavailableMessage: Unavailable, cancellationToken: ct);
    }

    public Task<AppResponse<ReportChoicesResponse>> GetReportChoicesAsync(CancellationToken ct = default)
    {
        return api.SendAsync<ReportChoicesResponse>(HttpMethod.Get, _root + "/reports/choices", cancellationToken: ct);
    }

    public Task<AppResponse<IReadOnlyList<ReportStudentResponse>>> FindStudentsAsync(string search, CancellationToken ct = default)
    {
        return api.SendAsync<IReadOnlyList<ReportStudentResponse>>(HttpMethod.Get, $"{_root}/reports/students?search={Uri.EscapeDataString(search)}", cancellationToken: ct);
    }

    public Task<AppResponse<FileContentResponse>> GetConsolidatedAsync(Guid programmeId, Guid termId, string format, CancellationToken ct = default)
    {
        return api.SendFileAsync($"{_root}/reports/consolidated/{programmeId:D}/{termId:D}/{format}", unavailableMessage: Unavailable, cancellationToken: ct);
    }

    public Task<AppResponse<FileContentResponse>> GetTranscriptAsync(Guid studentId, bool gradesOnly, CancellationToken ct = default)
    {
        return api.SendFileAsync($"{_root}/reports/transcripts/{studentId:D}?gradesOnly={(gradesOnly ? "true" : "false")}", unavailableMessage: Unavailable, cancellationToken: ct);
    }

    public Task<AppResponse<ReportingSettingsResponse>> GetSettingsAsync(CancellationToken ct = default)
    {
        return api.SendAsync<ReportingSettingsResponse>(HttpMethod.Get, _root + "/settings", cancellationToken: ct);
    }

    public Task<AppResponse<ReportingSettingsResponse>> SaveWeightingAsync(SaveWeightingRequest request, CancellationToken ct = default)
    {
        return api.SendAsync<ReportingSettingsResponse>(HttpMethod.Put, _root + "/settings/weights", request, cancellationToken: ct);
    }

    public Task<AppResponse<ReportingSettingsResponse>> RemoveWeightingAsync(Guid id, CancellationToken ct = default)
    {
        return api.SendAsync<ReportingSettingsResponse>(HttpMethod.Delete, _root + $"/settings/weights/{id:D}", cancellationToken: ct);
    }

    public Task<AppResponse<ReportingSettingsResponse>> SaveScaleAsync(SaveGradeScaleRequest request, CancellationToken ct = default)
    {
        return api.SendAsync<ReportingSettingsResponse>(HttpMethod.Put, _root + "/settings/scales", request, cancellationToken: ct);
    }

    public Task<AppResponse<ReportingSettingsResponse>> RemoveScaleAsync(Guid id, CancellationToken ct = default)
    {
        return api.SendAsync<ReportingSettingsResponse>(HttpMethod.Delete, _root + $"/settings/scales/{id:D}", cancellationToken: ct);
    }

    private string Marksheet(Guid offeringId)
    {
        return $"{_root}/marksheets/{offeringId:D}";
    }
}
