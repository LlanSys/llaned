using System.Globalization;
using LE.SharedKernel.Dtos.Common;
using LE.SharedKernel.Features.Review.Scripts.Dtos;
using LE.UI.Rcl.Features.Review.Common;
using LE.UI.Rcl.Features.Review.Common.Services;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Routing;
using MudBlazor;

namespace LE.UI.Rcl.Features.Review.Scripts.Components;

/// <summary>
/// One script: its pages beside each answer's suggestion and mark. Moderators see it read-only with Agree or Query.
/// Offline, a lecturer saves marks and comments and approves the script; reopening and new grades stay online.
/// </summary>
public partial class ReviewScriptView
{
    private readonly Dictionary<Guid, AnswerReviewPanel> _panels = [];
    private Dictionary<Guid, AnswerEdit> _edits = [];
    private ReviewScriptDetailResponse? _script;
    private Guid _loadedId;
    private Guid? _currentAnswer;
    private Guid? _focusNext;
    private string? _image;
    private int _page;
    private bool _busy;
    private bool _notFound;

    [Parameter]
    public Guid ScriptId
    {
        get; set;
    }

    /// <summary>The answer to start at, from the batch's flagged list.</summary>
    [Parameter]
    public Guid? StartAnswer
    {
        get; set;
    }

    [Parameter]
    public ReviewLinks Links { get; set; } = ReviewLinks.Online;

    /// <summary>Notices the host puts above the answers, such as the offline app's sync state.</summary>
    [Parameter]
    public RenderFragment? HeaderContent
    {
        get; set;
    }

    [Inject]
    private IReviewClient Client { get; set; } = default!;

    [Inject]
    private IDialogService Dialogs { get; set; } = default!;

    [Inject]
    private NavigationManager Navigation { get; set; } = default!;

    [Inject]
    private ISnackbar Snackbar { get; set; } = default!;

    private bool CanEdit => _script is { IsLocked: false, Status: "Open", Permissions.CanMark: true };

    private bool CanReopen => !Links.IsOffline && _script is { IsLocked: false, Status: "Approved", Permissions.CanMark: true };

    private string NotFoundText => Links.IsOffline ? "This script is not on this device." : "This script is not in review, or you cannot see it.";

    private bool HasUnsaved => CanEdit && _edits.Values.Any(edit => edit.IsChanged);

    private string LockedText => _script?.BatchStatus switch
    {
        "InSecondMarking" => "This batch is in second marking, so its marks are locked.",
        "InModeration" => "This batch is in moderation, so its marks are locked.",
        "Released" => "These marks are released.",
        _ => "These marks are final."
    };

    /// <summary>Collects the answer panels as they render, so the page can move the keyboard between them.</summary>
    private AnswerReviewPanel Panel
    {
        set
        {
            if (value is not null)
            {
                _panels[value.Answer.Id] = value;
            }
        }
    }

    protected override async Task OnParametersSetAsync()
    {
        if (_loadedId == ScriptId)
        {
            return;
        }

        _loadedId = ScriptId;
        _script = null;
        _image = null;
        _page = 0;
        _currentAnswer = null;
        await ReloadAsync();

        if (_script is null)
        {
            return;
        }

        var start = _script.Answers.FirstOrDefault(answer => answer.Id == StartAnswer);

        if (start is not null)
        {
            await GoToAsync(start);
        }

        if (_page == 0 && _script.PageCount > 0)
        {
            await ShowPageAsync(1);
        }
    }

    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (_focusNext is { } answerId && _panels.TryGetValue(answerId, out var panel))
        {
            _focusNext = null;
            await panel.FocusAsync();
        }
    }

    private string? ScriptLink(Guid? id)
    {
        return id is { } scriptId ? Links.Script(scriptId) : null;
    }

    /// <summary>Loads the script again, for example after the offline app synced it. Unsaved typing stays.</summary>
    public Task RefreshAsync()
    {
        return InvokeAsync(async () =>
        {
            var response = await Client.GetScriptAsync(ScriptId);

            if (response.IsSuccess && response.Data is { } script && script.Id == ScriptId)
            {
                Show(script, keepUnsaved: true);
                StateHasChanged();
            }
        });
    }

    private async Task ReloadAsync()
    {
        var id = ScriptId;
        var response = await Client.GetScriptAsync(id);

        if (id != ScriptId)
        {
            return;
        }

        _notFound = !response.IsSuccess;

        if (response.IsSuccess && response.Data is not null)
        {
            Show(response.Data, keepUnsaved: false);
        }
    }

    /// <summary>Shows the script as saved. Unsaved typing on other answers stays, unless the page is starting over.</summary>
    private void Show(ReviewScriptDetailResponse script, bool keepUnsaved, Guid? saved = null)
    {
        _script = script;
        _edits = script.Answers.ToDictionary(
            answer => answer.Id,
            answer => keepUnsaved && answer.Id != saved && _edits.TryGetValue(answer.Id, out var edit) && edit.IsChanged ? edit : new AnswerEdit(answer));
    }

    private async Task ShowPageAsync(int page)
    {
        var id = ScriptId;
        _page = page;
        var response = await Client.GetPageImageAsync(id, page);

        if (id == ScriptId && page == _page)
        {
            _image = response.IsSuccess && response.Data is not null
                ? $"data:{response.Data.ContentType};base64,{Convert.ToBase64String(response.Data.Content)}"
                : null;
        }
    }

    private async Task GoToAsync(ReviewAnswerResponse answer)
    {
        _currentAnswer = answer.Id;
        _focusNext = answer.Id;
        var first = answer.PageRefs?.Split([',', ' ', '-'], StringSplitOptions.RemoveEmptyEntries).FirstOrDefault();

        if (int.TryParse(first, CultureInfo.InvariantCulture, out var page) && page != _page && page >= 1 && page <= _script?.PageCount)
        {
            await ShowPageAsync(page);
        }
    }

    private async Task SaveAndNextAsync(Guid answerId)
    {
        var answer = _script?.Answers.FirstOrDefault(item => item.Id == answerId);

        if (_busy || _script is null || answer is null)
        {
            return;
        }

        var edit = _edits[answerId];

        if (edit.IsChanged || (answer.Decision == "Pending" && edit.Mark is not null))
        {
            var request = new SaveAnswerRequest
            {
                Mark = edit.Mark,
                InternalReason = edit.InternalReason,
                StudentComment = edit.StudentComment,
                RowVersion = _script.RowVersion
            };

            if (!await RunAsync(Client.SaveAnswerAsync(_script.Id, answerId, request), saved: answerId))
            {
                return;
            }
        }

        var answers = _script.Answers;
        var next = answers.SkipWhile(item => item.Id != answerId).Skip(1).FirstOrDefault();

        if (next is not null)
        {
            await GoToAsync(next);
        }
        else
        {
            _currentAnswer = null;
            Snackbar.Add("That was the last answer.", Severity.Info);
        }
    }

    private async Task NextFlaggedAsync()
    {
        if (_script is null)
        {
            return;
        }

        var answers = _script.Answers;
        var start = 0;

        for (var index = 0; index < answers.Count; index++)
        {
            if (answers[index].Id == _currentAnswer)
            {
                start = index + 1;
            }
        }

        var next = answers.Skip(start).Concat(answers.Take(start)).FirstOrDefault(answer => answer.IsFlagged && answer.Decision == "Pending");

        if (next is not null)
        {
            await GoToAsync(next);
        }
        else
        {
            Snackbar.Add("No flagged answers left on this script.", Severity.Info);
        }
    }

    private async Task ApproveAsync()
    {
        if (_script is null)
        {
            return;
        }

        if (HasUnsaved)
        {
            Snackbar.Add("Save your changes first.", Severity.Warning);
            return;
        }

        if (await RunAsync(Client.ApproveScriptAsync(_script.Id, _script.RowVersion)))
        {
            Snackbar.Add("Script approved.", Severity.Success);

            if (ScriptLink(_script.NextScriptId) is { } next)
            {
                Navigation.NavigateTo(next);
            }
        }
    }

    private async Task ReopenAsync()
    {
        if (_script is not null)
        {
            await RunAsync(Client.ReopenScriptAsync(_script.Id, _script.RowVersion));
        }
    }

    private async Task UseNewGradeAsync()
    {
        if (_script is null)
        {
            return;
        }

        var confirmed = await Dialogs.ShowMessageBoxAsync("Use New Grade", "This replaces the marks, reasons and comments on this script.",
            yesText: "Use New Grade", cancelText: "Cancel");

        if (confirmed == true && await RunAsync(Client.UseNewGradeAsync(_script.Id, _script.RowVersion), startOver: true))
        {
            Snackbar.Add("New grade in use.", Severity.Success);
        }
    }

    private async Task<bool> RunAsync(Task<AppResponse<ReviewScriptDetailResponse>> call, Guid? saved = null, bool startOver = false)
    {
        _busy = true;
        var response = await call;
        _busy = false;

        if (response.IsSuccess && response.Data is not null)
        {
            if (response.Data.Id == ScriptId)
            {
                Show(response.Data, keepUnsaved: !startOver, saved);
            }

            return true;
        }

        var conflict = ReviewUi.IsConflict(response);
        Snackbar.Add(ReviewUi.Message(response, "Could not save the change."), conflict ? Severity.Warning : Severity.Error);

        if (conflict)
        {
            await ReloadAsync();
        }

        return false;
    }

    private async Task ConfirmLeaveAsync(LocationChangingContext context)
    {
        if (!HasUnsaved)
        {
            return;
        }

        var leave = await Dialogs.ShowMessageBoxAsync("Leave Script", "Your unsaved marks will be lost.", yesText: "Leave", cancelText: "Stay");

        if (leave != true)
        {
            context.PreventNavigation();
        }
    }
}
