using LE.SharedKernel.Dtos.Common;
using LE.SharedKernel.Features.Assessment.Exams.Dtos;
using LE.SharedKernel.Features.Assessment.Questions.Dtos;
using LE.SharedKernel.Features.Assessment.Schemes.Dtos;
using LE.UI.Rcl.Features.AcademicRegistry.Common.Services;
using LE.UI.Rcl.Features.Assessment.Exams.Services;
using Microsoft.AspNetCore.Components;
using MudBlazor;

namespace LE.UI.Rcl.Features.Assessment.Exams.Components;

public partial class SchemeEditor
{
    private readonly List<SchemeRow> _rows = [];
    private IReadOnlyList<SchemeResponse> _history = [];
    private ExamDetailResponse? _loaded;
    private bool _revising;
    private string? _reason;

    [Parameter]
    [EditorRequired]
    public ExamDetailResponse Exam { get; set; } = default!;

    [Parameter]
    public EventCallback<ExamDetailResponse> Changed { get; set; }

    [Inject]
    private IExamsClient Client { get; set; } = default!;

    [Inject]
    private IAcademicPresentation Presentation { get; set; } = default!;

    [Inject]
    private ISnackbar Snackbar { get; set; } = default!;

    private bool Editable => Exam.Summary.Status is "Draft" or "ChangesRequested";

    private bool CanSaveDraft => Exam.Can.Author && Editable;

    private bool CanRevise => Exam.Can.Publish && Exam.Summary.Status == "Published";

    private bool ReadOnly => !(CanSaveDraft || (CanRevise && _revising));

    protected override async Task OnParametersSetAsync()
    {
        if (ReferenceEquals(_loaded, Exam))
        {
            return;
        }

        _loaded = Exam;
        _rows.Clear();
        var scheme = Exam.CurrentScheme;

        foreach (var target in Exam.Targets)
        {
            var answer = scheme?.Answers.FirstOrDefault(item => item.QuestionId == target.QuestionId && item.PartId == target.PartId);
            var row = new SchemeRow(target)
            {
                Answer = new SchemeAnswerRequest
                {
                    QuestionId = target.QuestionId,
                    PartId = target.PartId,
                    AllowPartialCredit = answer?.AllowPartialCredit ?? false,
                    CaseSensitive = answer?.CaseSensitive ?? false,
                    NumericValue = answer?.NumericValue,
                    Tolerance = answer?.Tolerance,
                    Unit = answer?.Unit,
                    ModelAnswer = answer?.ModelAnswer
                },
                Accepted = answer is null ? null : string.Join('\n', answer.AcceptedAnswers)
            };

            row.Correct.AddRange(answer?.CorrectOptions ?? []);
            row.Criteria.AddRange((scheme?.Criteria ?? []).Where(item => item.QuestionId == target.QuestionId && item.PartId == target.PartId)
                .Select(item => new RubricCriterionRequest
                {
                    QuestionId = item.QuestionId, PartId = item.PartId, Description = item.Description, MaxMarks = item.MaxMarks, LevelDescriptors = item.LevelDescriptors
                }));

            _rows.Add(row);
        }

        var history = await Client.GetSchemeHistoryAsync(Exam.Summary.Id);
        _history = history.Data ?? [];
    }

    private static void Toggle(SchemeRow row, string option, bool value)
    {
        if (row.Target.Type == "Mcq")
        {
            row.Correct.Clear();
        }

        row.Correct.Remove(option);

        if (value)
        {
            row.Correct.Add(option);
        }
    }

    private static void SetSingle(SchemeRow row, string? value)
    {
        row.Correct.Clear();

        if (!string.IsNullOrEmpty(value))
        {
            row.Correct.Add(value);
        }
    }

    private SchemeRequest Build()
    {
        var request = new SchemeRequest();

        foreach (var row in _rows)
        {
            row.Answer.CorrectOptions = row.Correct.ToList();
            row.Answer.AcceptedAnswers = (row.Accepted ?? string.Empty).Split('\n').Select(line => line.Trim()).Where(line => line.Length > 0).ToList();
            var filled = row.Target.Type switch
            {
                "Mcq" or "MultiSelect" or "TrueFalse" => row.Answer.CorrectOptions.Count > 0,
                "ShortText" => row.Answer.AcceptedAnswers.Count > 0,
                "Numeric" => row.Answer.NumericValue is not null,
                _ => !string.IsNullOrWhiteSpace(row.Answer.ModelAnswer)
            };

            if (filled)
            {
                row.Answer.Tolerance ??= row.Target.Type == "Numeric" ? 0 : null;
                request.Answers.Add(row.Answer);
            }

            request.Criteria.AddRange(row.Criteria);
        }

        return request;
    }

    private Task SaveAsync()
    {
        return ApplyAsync(Client.SaveSchemeAsync(Exam.Summary.Id, Build()));
    }

    private async Task ReviseAsync()
    {
        if (string.IsNullOrWhiteSpace(_reason))
        {
            Snackbar.Add("Give a reason for the revision.", Severity.Warning);
            return;
        }

        if (await ApplyAsync(Client.ReviseSchemeAsync(Exam.Summary.Id, new ReviseSchemeRequest { Reason = _reason, Scheme = Build() })))
        {
            _revising = false;
            _reason = null;
        }
    }

    private async Task<bool> ApplyAsync(Task<AppResponse<ExamDetailResponse>> operation)
    {
        var response = await operation;
        Snackbar.Add(response.Message ?? (response.IsSuccess ? "Saved." : "Could not save."), response.IsSuccess ? Severity.Success : Severity.Error);

        if (response.IsSuccess && response.Data is not null)
        {
            await Changed.InvokeAsync(response.Data);
            return true;
        }

        return false;
    }

    private sealed class SchemeRow(GradableTargetResponse target)
    {
        public GradableTargetResponse Target { get; } = target;
        public SchemeAnswerRequest Answer { get; set; } = new();
        public List<string> Correct { get; } = [];
        public string? Accepted { get; set; }
        public List<RubricCriterionRequest> Criteria { get; } = [];
    }
}
