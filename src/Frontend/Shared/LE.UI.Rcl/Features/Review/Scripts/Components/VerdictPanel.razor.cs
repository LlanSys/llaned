using LE.SharedKernel.Dtos.Common;
using LE.SharedKernel.Features.Review.Batches.Dtos;
using LE.SharedKernel.Features.Review.Scripts.Dtos;
using LE.UI.Rcl.Features.Review.Common;
using LE.UI.Rcl.Features.Review.Common.Services;
using Microsoft.AspNetCore.Components;
using MudBlazor;

namespace LE.UI.Rcl.Features.Review.Scripts.Components;

/// <summary>The moderator's verdict on this script, or adding it to the sample.</summary>
public partial class VerdictPanel
{
    private Guid _loadedFor;
    private string? _comment;
    private bool _busy;

    [Parameter]
    [EditorRequired]
    public ReviewScriptDetailResponse Script { get; set; } = default!;

    /// <summary>Raised when the page should load the script again.</summary>
    [Parameter]
    public EventCallback Changed
    {
        get; set;
    }

    [Inject]
    private IReviewClient Client { get; set; } = default!;

    [Inject]
    private ISnackbar Snackbar { get; set; } = default!;

    protected override void OnParametersSet()
    {
        if (_loadedFor != Script.Id)
        {
            _loadedFor = Script.Id;
            _comment = Script.VerdictComment;
        }
    }

    private Task AddAsync()
    {
        return RunAsync(Client.AddToSampleAsync(Script.BatchReviewId, new AddToSampleRequest { ScriptId = Script.Id, RowVersion = Script.BatchRowVersion }),
            "Added to the sample.");
    }

    private Task RecordAsync(string verdict)
    {
        var request = new RecordVerdictRequest
        {
            ScriptId = Script.Id,
            Verdict = verdict,
            Comment = _comment,
            RowVersion = Script.BatchRowVersion
        };

        return RunAsync(Client.RecordVerdictAsync(Script.BatchReviewId, request), "Verdict saved.");
    }

    private async Task RunAsync(Task<AppResponse<ReviewBatchDetailResponse>> call, string done)
    {
        _busy = true;
        var response = await call;
        _busy = false;

        if (response.IsSuccess)
        {
            Snackbar.Add(done, Severity.Success);
            await Changed.InvokeAsync();
            return;
        }

        var conflict = ReviewUi.IsConflict(response);
        Snackbar.Add(ReviewUi.Message(response, "Could not save the verdict."), conflict ? Severity.Warning : Severity.Error);

        if (conflict)
        {
            await Changed.InvokeAsync();
        }
    }
}
