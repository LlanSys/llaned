using LE.SharedKernel.Dtos.Common;
using LE.SharedKernel.Features.Reporting.Marksheets.Dtos;
using LE.SharedKernel.Features.Reporting.Reports.Dtos;
using LE.SharedKernel.Features.Reporting.Settings.Dtos;

namespace LE.UI.Rcl.Features.Reporting.Common.Services;

/// <summary>Reporting API operations used by the marksheet screens.</summary>
public interface IReportingClient
{
    Task<AppResponse<IReadOnlyList<MarksheetSummaryResponse>>> GetMarksheetsAsync(CancellationToken ct = default);

    Task<AppResponse<MarksheetResponse>> GetMarksheetAsync(Guid offeringId, CancellationToken ct = default);

    Task<AppResponse<MarksheetResponse>> IssueAsync(Guid offeringId, string fingerprint, CancellationToken ct = default);

    Task<AppResponse<MarksheetResponse>> SetExamIncludedAsync(Guid offeringId, Guid examId, bool included, CancellationToken ct = default);

    /// <summary>Format is pdf, xlsx or csv. Without a version the file shows the current draft.</summary>
    Task<AppResponse<FileContentResponse>> GetFileAsync(Guid offeringId, string format, int? version, CancellationToken ct = default);

    /// <summary>The latest issued marksheets in one ZIP. Format is pdf, xlsx or csv.</summary>
    Task<AppResponse<FileContentResponse>> GetZipAsync(IReadOnlyCollection<Guid> offeringIds, string format, CancellationToken ct = default);

    Task<AppResponse<ReportChoicesResponse>> GetReportChoicesAsync(CancellationToken ct = default);

    Task<AppResponse<IReadOnlyList<ReportStudentResponse>>> FindStudentsAsync(string search, CancellationToken ct = default);

    /// <summary>Format is pdf or xlsx.</summary>
    Task<AppResponse<FileContentResponse>> GetConsolidatedAsync(Guid programmeId, Guid termId, string format, CancellationToken ct = default);

    Task<AppResponse<FileContentResponse>> GetTranscriptAsync(Guid studentId, bool gradesOnly, CancellationToken ct = default);

    Task<AppResponse<ReportingSettingsResponse>> GetSettingsAsync(CancellationToken ct = default);

    Task<AppResponse<ReportingSettingsResponse>> SaveWeightingAsync(SaveWeightingRequest request, CancellationToken ct = default);

    Task<AppResponse<ReportingSettingsResponse>> RemoveWeightingAsync(Guid id, CancellationToken ct = default);

    Task<AppResponse<ReportingSettingsResponse>> SaveScaleAsync(SaveGradeScaleRequest request, CancellationToken ct = default);

    Task<AppResponse<ReportingSettingsResponse>> RemoveScaleAsync(Guid id, CancellationToken ct = default);
}
