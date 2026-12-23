using LE.SharedKernel.Dtos.Common;
using LE.SharedKernel.Features.AcademicRegistry.Common.Dtos;
using LE.SharedKernel.Features.Assessment.Exams.Dtos;
using LE.SharedKernel.Features.Assessment.Questions.Dtos;
using LE.SharedKernel.Features.Assessment.Schemes.Dtos;
using LE.SharedKernel.Features.Assessment.Sections.Dtos;
using LE.UI.Blazor.Configuration;
using LE.UI.Blazor.Features.Shared.BackendApi;
using LE.UI.Blazor.Features.Shared.BackendApi.Contracts.Interfaces;
using LE.UI.Rcl.Features.Assessment.Exams.Services;
using Microsoft.Extensions.Options;

namespace LE.UI.Blazor.Features.Assessment.Exams.Implementations;

internal sealed class ExamsClient(IBackendApiClient api, IOptions<BackendApiSettings> settings) : IExamsClient
{
    private readonly string _root = EndpointFormatter.Format(settings.Value.Endpoints.Assessment.Root, settings.Value.Version).TrimEnd('/');

    public Task<AppResponse<AcademicPage<ExamSummaryResponse>>> GetExamsAsync(string? status, int page, int pageSize, CancellationToken ct = default)
    {
        var query = PagedQuery.For(page, pageSize, ("status", status));
        return api.SendAsync<AcademicPage<ExamSummaryResponse>>(HttpMethod.Get, Path("exams") + query, cancellationToken: ct);
    }

    public Task<AppResponse<ExamDetailResponse>> GetExamAsync(Guid id, CancellationToken ct = default)
    {
        return Send(HttpMethod.Get, $"exams/{id:D}", null, ct);
    }

    public Task<AppResponse<ExamDetailResponse>> CreateExamAsync(ExamRequest request, CancellationToken ct = default)
    {
        return Send(HttpMethod.Post, "exams", request, ct);
    }

    public Task<AppResponse<ExamDetailResponse>> UpdateExamAsync(Guid id, ExamRequest request, CancellationToken ct = default)
    {
        return Send(HttpMethod.Put, $"exams/{id:D}", request, ct);
    }

    public Task<AppResponse<ExamDetailResponse>> SaveSectionAsync(Guid examId, Guid? sectionId, SectionRequest request, CancellationToken ct = default)
    {
        return sectionId is { } id
            ? Send(HttpMethod.Put, $"exams/{examId:D}/sections/{id:D}", request, ct)
            : Send(HttpMethod.Post, $"exams/{examId:D}/sections", request, ct);
    }

    public Task<AppResponse<ExamDetailResponse>> DeleteSectionAsync(Guid examId, Guid sectionId, CancellationToken ct = default)
    {
        return Send(HttpMethod.Delete, $"exams/{examId:D}/sections/{sectionId:D}", null, ct);
    }

    public Task<AppResponse<ExamDetailResponse>> AddQuestionAsync(Guid examId, Guid sectionId, QuestionRequest request, CancellationToken ct = default)
    {
        return Send(HttpMethod.Post, $"exams/{examId:D}/sections/{sectionId:D}/questions", request, ct);
    }

    public Task<AppResponse<ExamDetailResponse>> UpdateQuestionAsync(Guid examId, Guid questionId, QuestionRequest request, CancellationToken ct = default)
    {
        return Send(HttpMethod.Put, $"exams/{examId:D}/questions/{questionId:D}", request, ct);
    }

    public Task<AppResponse<ExamDetailResponse>> DeleteQuestionAsync(Guid examId, Guid questionId, CancellationToken ct = default)
    {
        return Send(HttpMethod.Delete, $"exams/{examId:D}/questions/{questionId:D}", null, ct);
    }

    public Task<AppResponse<ExamDetailResponse>> SaveSchemeAsync(Guid examId, SchemeRequest request, CancellationToken ct = default)
    {
        return Send(HttpMethod.Put, $"exams/{examId:D}/scheme", request, ct);
    }

    public Task<AppResponse<ExamDetailResponse>> ReviseSchemeAsync(Guid examId, ReviseSchemeRequest request, CancellationToken ct = default)
    {
        return Send(HttpMethod.Post, $"exams/{examId:D}/scheme/revisions", request, ct);
    }

    public Task<AppResponse<ExamDetailResponse>> WorkflowAsync(Guid examId, string action, string? comment, CancellationToken ct = default)
    {
        return Send(HttpMethod.Post, $"exams/{examId:D}/{Uri.EscapeDataString(action)}", new ExamWorkflowRequest { Comment = comment }, ct);
    }

    public Task<AppResponse<IReadOnlyList<SchemeResponse>>> GetSchemeHistoryAsync(Guid examId, CancellationToken ct = default)
    {
        return api.SendAsync<IReadOnlyList<SchemeResponse>>(HttpMethod.Get, Path($"exams/{examId:D}/scheme/history"), cancellationToken: ct);
    }

    public Task<AppResponse<FileContentResponse>> DownloadBookletsAsync(Guid examId, CancellationToken ct = default)
    {
        return api.SendFileAsync(Path($"exams/{examId:D}/booklets"), unavailableMessage: "The booklet service is unavailable. Please try again.",
            cancellationToken: ct);
    }

    private Task<AppResponse<ExamDetailResponse>> Send(HttpMethod method, string relative, object? body, CancellationToken ct)
    {
        return api.SendAsync<ExamDetailResponse>(method, Path(relative), body, cancellationToken: ct);
    }

    private string Path(string relative)
    {
        return _root + "/" + relative;
    }
}
