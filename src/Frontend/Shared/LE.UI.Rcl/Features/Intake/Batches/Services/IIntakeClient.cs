using LE.SharedKernel.Dtos.Common;
using LE.SharedKernel.Features.AcademicRegistry.Common.Dtos;
using LE.SharedKernel.Features.Intake.Batches.Dtos;
using LE.SharedKernel.Features.Intake.Exceptions.Dtos;
using LE.SharedKernel.Features.Intake.Scripts.Dtos;

namespace LE.UI.Rcl.Features.Intake.Batches.Services;

public interface IIntakeClient
{
    Task<AppResponse<AcademicPage<BatchSummaryResponse>>> GetBatchesAsync(string? status, int page, int pageSize, CancellationToken ct = default);

    Task<AppResponse<BatchDetailResponse>> GetBatchAsync(Guid id, CancellationToken ct = default);

    Task<AppResponse<AcademicPage<IntakeExamOptionResponse>>> GetExamsAsync(string? search, int page, int pageSize, CancellationToken ct = default);

    Task<AppResponse<BatchDetailResponse>> CreateBatchAsync(CreateBatchRequest request, CancellationToken ct = default);

    Task<AppResponse<BatchDetailResponse>> SubmitBatchAsync(Guid id, CancellationToken ct = default);

    Task<AppResponse<BatchDetailResponse>> ExtendWindowAsync(Guid id, ExtendWindowRequest request, CancellationToken ct = default);

    Task<AppResponse<BatchDetailResponse>> CloseWindowAsync(Guid id, CancellationToken ct = default);

    Task<AppResponse<ScriptSummaryResponse>> UploadScriptAsync(Guid batchId, Stream content, string fileName, string? registrationNumber,
        CancellationToken ct = default);

    Task<AppResponse<bool>> DeleteScriptAsync(Guid batchId, Guid scriptId, CancellationToken ct = default);

    Task<AppResponse<ScriptDetailResponse>> GetScriptAsync(Guid id, CancellationToken ct = default);

    Task<AppResponse<ScriptDetailResponse>> ReprocessScriptAsync(Guid id, CancellationToken ct = default);

    Task<AppResponse<FileContentResponse>> GetPageImageAsync(Guid scriptId, int page, CancellationToken ct = default);

    Task<AppResponse<AcademicPage<ExceptionQueueItemResponse>>> GetExceptionsAsync(Guid? batchId, string? status, int page, int pageSize, CancellationToken ct = default);

    Task<AppResponse<ScriptDetailResponse>> ResolveExceptionAsync(Guid exceptionId, ResolveExceptionRequest request, CancellationToken ct = default);
}
