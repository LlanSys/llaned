using LE.SharedKernel.Features.Review.Scripts.Dtos;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using MudBlazor;

namespace LE.UI.Rcl.Features.Review.Scripts.Components;

/// <summary>One answer: the suggestion and why, beside the lecturer's mark. Ctrl+Enter saves and moves on.</summary>
public partial class AnswerReviewPanel
{
    private MudNumericField<decimal?>? _mark;

    [Parameter]
    [EditorRequired]
    public ReviewAnswerResponse Answer { get; set; } = default!;

    [Parameter]
    [EditorRequired]
    public AnswerEdit Edit { get; set; } = default!;

    [Parameter]
    public bool ReadOnly
    {
        get; set;
    }

    [Parameter]
    public bool Busy
    {
        get; set;
    }

    [Parameter]
    public EventCallback<Guid> SaveAndNext
    {
        get; set;
    }

    private bool NeedsReason => Answer.SuggestedMark is { } suggested && Edit.Mark is { } mark && mark != suggested;

    /// <summary>Moves the keyboard to this answer's mark, bringing it into view.</summary>
    public async Task FocusAsync()
    {
        if (_mark is not null)
        {
            await _mark.FocusAsync();
        }
    }

    private Task OnKeyDownAsync(KeyboardEventArgs args)
    {
        return args is { CtrlKey: true, Key: "Enter" } && !Busy ? SaveAndNext.InvokeAsync(Answer.Id) : Task.CompletedTask;
    }
}
