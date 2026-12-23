using LE.SharedKernel.Dtos.Common;
using LE.SharedKernel.Features.Review.SecondMarkings.Dtos;
using LE.UI.Rcl.Features.Review.Common;
using LE.UI.Rcl.Features.Review.Common.Services;
using LE.UI.Rcl.Features.Review.SecondMarkings.Services;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Routing;
using MudBlazor;

namespace LE.UI.Rcl.Features.Review.SecondMarkings.Components;

/// <summary>
/// One script's second marking: the second marker marks its pages blind, then both marks stand side by side until the
/// average, the two markers or the third marker settles them.
/// </summary>
public partial class SecondMarkingView
{
    private readonly Dictionary<Guid, SecondMarkPanel> _panels = [];
    private Dictionary<Guid, SecondMarkEdit> _edits = [];
    private SecondMarkingDetailResponse? _script;
    private Guid _loadedId;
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

    [Inject]
    private ISecondMarkingClient Client { get; set; } = default!;

    [Inject]
    private IReviewClient Reviews { get; set; } = default!;

    [Inject]
    private IDialogService Dialogs { get; set; } = default!;

    [Inject]
    private ISnackbar Snackbar { get; set; } = default!;

    private bool HasUnsaved => _script is { CanMark: true } && _edits.Values.Any(edit => edit.IsChanged);

    private string Explanation => _script switch
    {
        null => string.Empty,
        { CanMark: true } => "Mark this script on your own. The first marks and suggestions stay hidden until you finish it.",
        { Status: "Open" } => "The second marker has not finished this script.",
        { CanAccept: true } => "The other marker suggested marks. Accept them, or suggest your own.",
        { CanPropose: true, ProposedBy: not null } => "Your suggestion is waiting for the other marker.",
        { CanPropose: true } => "The two totals are too far apart. Suggest the marks you both agree on, with a reason.",
        { Status: "Differs" } => "The two totals are too far apart, so the markers must agree the marks.",
        { CanDecide: true } => "The markers could not agree. Decide the marks, with a reason.",
        { Status: "WithThirdMarker" } => "The markers could not agree, so the third marker decides.",
        _ => $"{SecondMarkingUi.Outcome(_script.Outcome)}. Both original marks are kept."
    };

    private SecondMarkPanel Panel
    {
        set
        {
            if (value is not null)
            {
                _panels[value.Answer.AnswerId] = value;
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
        await LoadAsync();

        if (_script is { PageCount: > 0 })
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

    private static string? Link(Guid? id)
    {
        return id is { } scriptId ? ReviewLinks.SecondMarking(scriptId) : null;
    }

    private async Task LoadAsync()
    {
        var id = ScriptId;
        var response = await Client.GetAsync(id);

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

    private void Show(SecondMarkingDetailResponse script, bool keepUnsaved, Guid? saved = null)
    {
        _script = script;
        _edits = script.Answers.ToDictionary(
            answer => answer.AnswerId,
            answer => keepUnsaved && answer.AnswerId != saved && _edits.TryGetValue(answer.AnswerId, out var edit) && edit.IsChanged ? edit : new SecondMarkEdit(answer));
    }

    private async Task ShowPageAsync(int page)
    {
        var id = ScriptId;
        _page = page;
        var response = await Reviews.GetPageImageAsync(id, page);

        if (id == ScriptId && page == _page)
        {
            _image = response.IsSuccess && response.Data is not null
                ? $"data:{response.Data.ContentType};base64,{Convert.ToBase64String(response.Data.Content)}"
                : null;
        }
    }

    private async Task SaveAndNextAsync(Guid answerId)
    {
        if (_busy || _script is null)
        {
            return;
        }

        var edit = _edits[answerId];

        if (edit.IsChanged)
        {
            var request = new SaveSecondMarkRequest { Mark = edit.Mark, Comment = edit.Comment, RowVersion = _script.RowVersion };

            if (!await RunAsync(Client.SaveMarkAsync(_script.ScriptId, answerId, request), saved: answerId))
            {
                return;
            }
        }

        var next = _script.Answers.SkipWhile(item => item.AnswerId != answerId).Skip(1).FirstOrDefault();

        if (next is not null)
        {
            _focusNext = next.AnswerId;
        }
        else
        {
            Snackbar.Add("That was the last answer. Finish the script when every mark is saved.", Severity.Info);
        }
    }

    private async Task FinishAsync()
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

        var confirmed = await Dialogs.ShowMessageBoxAsync("Finish Script", "You will see the first marks, and yours can no longer change.",
            yesText: "Finish", cancelText: "Cancel");

        if (confirmed == true && await RunAsync(Client.FinishAsync(_script.ScriptId, _script.RowVersion)))
        {
            Snackbar.Add("Script finished.", Severity.Success);
        }
    }

    private async Task SettleAsync(SettleMarksRequest request)
    {
        if (_script is null)
        {
            return;
        }

        var decides = _script.CanDecide;

        if (await RunAsync(decides ? Client.DecideAsync(_script.ScriptId, request) : Client.ProposeAsync(_script.ScriptId, request)))
        {
            Snackbar.Add(decides ? "Marks decided." : "Marks suggested.", Severity.Success);
        }
    }

    private async Task AcceptAsync()
    {
        if (_script is not null && await RunAsync(Client.AcceptAsync(_script.ScriptId, _script.RowVersion)))
        {
            Snackbar.Add("Marks agreed.", Severity.Success);
        }
    }

    private async Task SendToThirdMarkerAsync(string reason)
    {
        if (_script is not null && await RunAsync(Client.SendToThirdMarkerAsync(_script.ScriptId, reason, _script.RowVersion)))
        {
            Snackbar.Add("Sent to the third marker.", Severity.Success);
        }
    }

    private async Task<bool> RunAsync(Task<AppResponse<SecondMarkingDetailResponse>> call, Guid? saved = null)
    {
        _busy = true;
        var response = await call;
        _busy = false;

        if (response.IsSuccess && response.Data is not null)
        {
            if (response.Data.ScriptId == ScriptId)
            {
                Show(response.Data, keepUnsaved: true, saved);
            }

            return true;
        }

        var conflict = ReviewUi.IsConflict(response);
        Snackbar.Add(ReviewUi.Message(response, "Could not save the change."), conflict ? Severity.Warning : Severity.Error);

        if (conflict)
        {
            await LoadAsync();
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
