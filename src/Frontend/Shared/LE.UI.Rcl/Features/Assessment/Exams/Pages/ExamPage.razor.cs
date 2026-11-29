using LE.SharedKernel.Dtos.Common;
using LE.SharedKernel.Features.Assessment.Exams.Dtos;
using LE.SharedKernel.Features.Assessment.Questions.Dtos;
using LE.SharedKernel.Features.Assessment.Sections.Dtos;
using LE.UI.Rcl.Features.AcademicRegistry.Common.Services;
using LE.UI.Rcl.Features.Assessment.Exams.Components;
using LE.UI.Rcl.Features.Assessment.Exams.Services;
using Microsoft.AspNetCore.Components;
using MudBlazor;

namespace LE.UI.Rcl.Features.Assessment.Exams.Pages;

public partial class ExamPage
{
    private ExamDetailResponse? _exam;
    private ExamRequest _details = new();
    private SectionRequest _section = new();
    private QuestionRequest _question = new();
    private Guid? _sectionId;
    private Guid? _questionSectionId;
    private Guid? _questionId;
    private bool _sectionEditing;

    [Parameter]
    public Guid ExamId { get; set; }

    [Inject]
    private IExamsClient Client { get; set; } = default!;

    [Inject]
    private IAcademicPresentation Presentation { get; set; } = default!;

    [Inject]
    private ISnackbar Snackbar { get; set; } = default!;

    private bool CanEdit => _exam is not null && _exam.Can.Author && _exam.Summary.Status is "Draft" or "ChangesRequested";

    protected override async Task OnParametersSetAsync()
    {
        var response = await Client.GetExamAsync(ExamId);

        if (response.IsSuccess && response.Data is not null)
        {
            Apply(response.Data);
        }
        else
        {
            Snackbar.Add(response.Message ?? "Could not load the exam.", Severity.Warning);
        }
    }

    private void Apply(ExamDetailResponse exam)
    {
        _exam = exam;
        _details = new ExamRequest
        {
            CourseOfferingId = exam.Summary.CourseOfferingId,
            Title = exam.Summary.Title,
            Kind = exam.Summary.Kind,
            Instructions = exam.Instructions,
            DurationMinutes = exam.DurationMinutes,
            ScheduledOn = exam.Summary.ScheduledOn
        };
    }

    private void OnChanged(ExamDetailResponse exam)
    {
        Apply(exam);
    }

    private async Task<bool> ReportAsync(Task<AppResponse<ExamDetailResponse>> operation)
    {
        var response = await operation;
        Snackbar.Add(response.Message ?? (response.IsSuccess ? "Saved." : "Could not save."), response.IsSuccess ? Severity.Success : Severity.Error);

        if (response.IsSuccess && response.Data is not null)
        {
            Apply(response.Data);
            return true;
        }

        return false;
    }

    private Task SaveDetailsAsync()
    {
        return ReportAsync(Client.UpdateExamAsync(ExamId, _details));
    }

    private void BeginAddSection()
    {
        _sectionId = null;
        _section = new SectionRequest { Order = (_exam?.Sections.Count ?? 0) + 1 };
        _sectionEditing = true;
    }

    private void BeginEditSection(SectionResponse section)
    {
        _sectionId = section.Id;
        _section = new SectionRequest { Title = section.Title, Instructions = section.Instructions, Order = section.Order, RequiredAnswers = section.RequiredAnswers };
        _sectionEditing = true;
    }

    private async Task SaveSectionAsync()
    {
        if (await ReportAsync(Client.SaveSectionAsync(ExamId, _sectionId, _section)))
        {
            _sectionEditing = false;
        }
    }

    private Task DeleteSectionAsync(Guid sectionId)
    {
        return ReportAsync(Client.DeleteSectionAsync(ExamId, sectionId));
    }

    private void BeginAddQuestion(SectionResponse section)
    {
        _questionSectionId = section.Id;
        _questionId = null;
        var count = _exam?.Sections.Sum(item => item.Questions.Count) ?? 0;
        _question = new QuestionRequest { Number = (count + 1).ToString(System.Globalization.CultureInfo.InvariantCulture), Order = section.Questions.Count + 1 };
    }

    private void BeginEditQuestion(SectionResponse section, QuestionResponse question)
    {
        _questionSectionId = section.Id;
        _questionId = question.Id;
        _question = QuestionEditor.ToRequest(question);
    }

    private void CancelQuestion()
    {
        _questionSectionId = null;
        _questionId = null;
    }

    private async Task SaveQuestionAsync(QuestionRequest request)
    {
        var operation = _questionId is { } questionId
            ? Client.UpdateQuestionAsync(ExamId, questionId, request)
            : Client.AddQuestionAsync(ExamId, _questionSectionId!.Value, request);

        if (await ReportAsync(operation))
        {
            CancelQuestion();
        }
    }

    private Task DeleteQuestionAsync(Guid questionId)
    {
        return ReportAsync(Client.DeleteQuestionAsync(ExamId, questionId));
    }
}
