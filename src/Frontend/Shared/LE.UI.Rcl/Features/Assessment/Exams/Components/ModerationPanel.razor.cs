using LE.SharedKernel.Features.Assessment.Exams.Dtos;
using LE.SharedKernel.Features.Assessment.Questions.Dtos;
using LE.UI.Rcl.Features.AcademicRegistry.Common.Services;
using LE.UI.Rcl.Features.Assessment.Exams.Services;
using Microsoft.AspNetCore.Components;
using MudBlazor;

namespace LE.UI.Rcl.Features.Assessment.Exams.Components;

public partial class ModerationPanel
{
    private IReadOnlyDictionary<string, AcademicUser> _users = new Dictionary<string, AcademicUser>();
    private string? _comment;

    [Parameter]
    [EditorRequired]
    public ExamDetailResponse Exam { get; set; } = default!;

    [Parameter]
    public EventCallback<ExamDetailResponse> Changed { get; set; }

    [Inject]
    private IExamsClient Client { get; set; } = default!;

    [Inject]
    private IAcademicUserDirectory Users { get; set; } = default!;

    [Inject]
    private IAcademicPresentation Presentation { get; set; } = default!;

    [Inject]
    private ISnackbar Snackbar { get; set; } = default!;

    protected override async Task OnParametersSetAsync()
    {
        var ids = Exam.Log.Select(entry => entry.ActorId).Distinct(StringComparer.Ordinal).ToList();
        _users = await Users.ResolveAsync(ids, CancellationToken.None);
    }

    private static string Action(string action)
    {
        return action switch
        {
            "Submitted" => "Submitted",
            "ChangesRequested" => "Changes requested",
            "SchemeRevised" => "Scheme revised",
            _ => action
        };
    }

    private string Name(string userId)
    {
        return _users.TryGetValue(userId, out var user) ? user.DisplayName : "Workspace user";
    }

    private string Expected(GradableTargetResponse target)
    {
        var answer = Exam.CurrentScheme?.Answers.FirstOrDefault(item => item.QuestionId == target.QuestionId && item.PartId == target.PartId);

        if (answer is null)
        {
            return "no answer in the scheme";
        }

        return target.Type switch
        {
            "Mcq" or "MultiSelect" or "TrueFalse" => string.Join(", ", answer.CorrectOptions),
            "ShortText" => string.Join(" / ", answer.AcceptedAnswers),
            "Numeric" => $"{answer.NumericValue} ± {answer.Tolerance} {answer.Unit}".Trim(),
            _ => answer.ModelAnswer ?? string.Empty
        };
    }

    private async Task ActAsync(string action)
    {
        var response = await Client.WorkflowAsync(Exam.Summary.Id, action, _comment);
        Snackbar.Add(response.Message ?? (response.IsSuccess ? "Done." : "Could not complete the step."), response.IsSuccess ? Severity.Success : Severity.Error);

        if (response.IsSuccess && response.Data is not null)
        {
            _comment = null;
            await Changed.InvokeAsync(response.Data);
        }
    }
}
