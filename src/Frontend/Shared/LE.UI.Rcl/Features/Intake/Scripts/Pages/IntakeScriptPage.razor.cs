using LE.SharedKernel.Features.Intake.Batches.Dtos;
using LE.SharedKernel.Features.Intake.Exceptions.Dtos;
using LE.SharedKernel.Features.Intake.Scripts.Dtos;
using LE.UI.Rcl.Features.AcademicRegistry.Common.Services;
using LE.UI.Rcl.Features.Intake.Batches.Services;
using Microsoft.AspNetCore.Components;
using MudBlazor;

namespace LE.UI.Rcl.Features.Intake.Scripts.Pages;

/// <summary>Script viewer and exception resolver: the page image beside the student picker or answer editor.</summary>
public partial class IntakeScriptPage
{
    private readonly Dictionary<Guid, string> _corrections = [];
    private ScriptDetailResponse? _script;
    private IReadOnlyList<MissingStudentResponse> _candidates = [];
    private MissingStudentResponse? _student;
    private string? _image;
    private string? _note;
    private int _page;
    private bool _busy;

    [Parameter]
    public Guid ScriptId
    {
        get; set;
    }

    [Inject]
    private IIntakeClient Client { get; set; } = default!;

    [Inject]
    private IAcademicPresentation Presentation { get; set; } = default!;

    [Inject]
    private ISnackbar Snackbar { get; set; } = default!;

    protected override async Task OnParametersSetAsync()
    {
        var response = await Client.GetScriptAsync(ScriptId);

        if (response.IsSuccess && response.Data is not null)
        {
            await ApplyAsync(response.Data);
        }
        else
        {
            Snackbar.Add(response.Message ?? "Could not load the script.", Severity.Warning);
        }
    }

    private static bool IsMatchProblem(string kind)
    {
        return kind is "UnreadableQr" or "QrMismatch" or "UnknownStudent" or "DuplicateStudent" or "NotOnRoster";
    }

    private TranscribedAnswerResponse? Answer(Guid? answerId)
    {
        return _script?.Answers.FirstOrDefault(answer => answer.Id == answerId);
    }

    private async Task ApplyAsync(ScriptDetailResponse script)
    {
        _script = script;
        _note = null;
        _student = null;
        _corrections.Clear();

        foreach (var exception in script.Exceptions.Where(item => item.Status == "Open" && item.Kind == "LowConfidence"))
        {
            _corrections[exception.Id] = Answer(exception.AnswerId)?.Text ?? string.Empty;
        }

        if (script.Exceptions.Any(item => item.Status == "Open" && IsMatchProblem(item.Kind)))
        {
            var batch = await Client.GetBatchAsync(script.Summary.BatchId);
            _candidates = batch.Data?.Checks.MissingStudents ?? [];
        }

        var first = script.Pages.FirstOrDefault(page => page.HasImage);

        if (first is not null && (_page == 0 || script.Pages.All(page => page.PageNumber != _page)))
        {
            await ShowPageAsync(first.PageNumber);
        }
    }

    private async Task ShowPageAsync(int page)
    {
        _page = page;
        var response = await Client.GetPageImageAsync(ScriptId, page);
        _image = response.IsSuccess && response.Data is not null
            ? $"data:{response.Data.ContentType};base64,{Convert.ToBase64String(response.Data.Content)}"
            : null;
    }

    private Task<IEnumerable<MissingStudentResponse>> SearchStudentsAsync(string? text, CancellationToken cancellationToken)
    {
        var term = text?.Trim() ?? string.Empty;
        IEnumerable<MissingStudentResponse> matches = _candidates
            .Where(student => term.Length == 0 || student.RegistrationNumber.Contains(term, StringComparison.OrdinalIgnoreCase)
                || student.FullName.Contains(term, StringComparison.OrdinalIgnoreCase))
            .Take(25)
            .ToList();

        return Task.FromResult(matches);
    }

    private async Task ResolveAsync(IntakeExceptionResponse exception, string action)
    {
        var request = new ResolveExceptionRequest
        {
            Action = action,
            StudentId = action == "AssignStudent" ? _student?.StudentId : null,
            Text = action == "Correct" ? _corrections.GetValueOrDefault(exception.Id) ?? string.Empty : null,
            Note = _note
        };

        _busy = true;
        var response = await Client.ResolveExceptionAsync(exception.Id, request);
        _busy = false;
        Snackbar.Add(response.Message ?? (response.IsSuccess ? "Resolved." : "Could not resolve the exception."),
            response.IsSuccess ? Severity.Success : Severity.Error);

        if (response.IsSuccess && response.Data is not null)
        {
            await ApplyAsync(response.Data);
        }
    }

    private async Task ReprocessAsync()
    {
        _busy = true;
        var response = await Client.ReprocessScriptAsync(ScriptId);
        _busy = false;
        Snackbar.Add(response.Message ?? (response.IsSuccess ? "Queued for processing." : "Could not reprocess the script."),
            response.IsSuccess ? Severity.Success : Severity.Error);

        if (response.IsSuccess && response.Data is not null)
        {
            await ApplyAsync(response.Data);
        }
    }
}
