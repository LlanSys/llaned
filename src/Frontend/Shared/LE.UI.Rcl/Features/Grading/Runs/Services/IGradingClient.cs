using LE.SharedKernel.Dtos.Common;
using LE.SharedKernel.Features.AcademicRegistry.Common.Dtos;
using LE.SharedKernel.Features.Grading.Runs.Dtos;
using LE.SharedKernel.Features.Grading.Scripts.Dtos;

namespace LE.UI.Rcl.Features.Grading.Runs.Services;

public interface IGradingClient
{
    Task<AppResponse<AcademicPage<GradingRunSummaryResponse>>> GetRunsAsync(string? status, int page, int pageSize, CancellationToken ct = default);

    Task<AppResponse<GradingRunDetailResponse>> GetRunAsync(Guid id, CancellationToken ct = default);

    Task<AppResponse<AcademicPage<GradableBatchResponse>>> GetGradableBatchesAsync(string? search, int page, int pageSize, CancellationToken ct = default);

    Task<AppResponse<GradingRunDetailResponse>> StartRunAsync(StartGradingRunRequest request, CancellationToken ct = default);

    Task<AppResponse<GradingRunDetailResponse>> CancelRunAsync(Guid id, CancellationToken ct = default);

    Task<AppResponse<GradingRunDetailResponse>> ResumeRunAsync(Guid id, CancellationToken ct = default);

    Task<AppResponse<ScriptGradeDetailResponse>> GetScriptGradeAsync(Guid id, CancellationToken ct = default);

    Task<AppResponse<IReadOnlyList<ScriptGradeSummaryResponse>>> GetHistoryAsync(Guid scriptId, CancellationToken ct = default);

    Task<AppResponse<ScriptGradeSummaryResponse>> RegradeAsync(Guid scriptGradeId, CancellationToken ct = default);

    Task<AppResponse<FileContentResponse>> GetPageImageAsync(Guid scriptGradeId, int page, CancellationToken ct = default);
}
