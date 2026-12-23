using LE.SharedKernel.Dtos.Common;
using LE.SharedKernel.Features.AcademicRegistry.Common.Dtos;
using LE.SharedKernel.Features.Assessment.Exams.Dtos;
using LE.SharedKernel.Features.Assessment.Questions.Dtos;
using LE.SharedKernel.Features.Assessment.Schemes.Dtos;
using LE.SharedKernel.Features.Assessment.Sections.Dtos;

namespace LE.UI.Rcl.Features.Assessment.Exams.Services;

public interface IExamsClient
{
    Task<AppResponse<AcademicPage<ExamSummaryResponse>>> GetExamsAsync(string? status, int page, int pageSize, CancellationToken ct = default);

    Task<AppResponse<ExamDetailResponse>> GetExamAsync(Guid id, CancellationToken ct = default);

    Task<AppResponse<ExamDetailResponse>> CreateExamAsync(ExamRequest request, CancellationToken ct = default);

    Task<AppResponse<ExamDetailResponse>> UpdateExamAsync(Guid id, ExamRequest request, CancellationToken ct = default);

    Task<AppResponse<ExamDetailResponse>> SaveSectionAsync(Guid examId, Guid? sectionId, SectionRequest request, CancellationToken ct = default);

    Task<AppResponse<ExamDetailResponse>> DeleteSectionAsync(Guid examId, Guid sectionId, CancellationToken ct = default);

    Task<AppResponse<ExamDetailResponse>> AddQuestionAsync(Guid examId, Guid sectionId, QuestionRequest request, CancellationToken ct = default);

    Task<AppResponse<ExamDetailResponse>> UpdateQuestionAsync(Guid examId, Guid questionId, QuestionRequest request, CancellationToken ct = default);

    Task<AppResponse<ExamDetailResponse>> DeleteQuestionAsync(Guid examId, Guid questionId, CancellationToken ct = default);

    Task<AppResponse<ExamDetailResponse>> SaveSchemeAsync(Guid examId, SchemeRequest request, CancellationToken ct = default);

    Task<AppResponse<ExamDetailResponse>> ReviseSchemeAsync(Guid examId, ReviseSchemeRequest request, CancellationToken ct = default);

    /// <summary>Workflow step: submit, approve, request-changes, publish or archive.</summary>
    Task<AppResponse<ExamDetailResponse>> WorkflowAsync(Guid examId, string action, string? comment, CancellationToken ct = default);

    Task<AppResponse<IReadOnlyList<SchemeResponse>>> GetSchemeHistoryAsync(Guid examId, CancellationToken ct = default);

    Task<AppResponse<FileContentResponse>> DownloadBookletsAsync(Guid examId, CancellationToken ct = default);
}
