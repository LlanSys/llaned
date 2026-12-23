using LE.SharedKernel.Features.Review.SecondMarkings.Dtos;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using MudBlazor;

namespace LE.UI.Rcl.Features.Review.SecondMarkings.Components;

/// <summary>One answer for the second marker: what the scheme expects and their own mark. Ctrl+Enter saves and moves on.</summary>
public partial class SecondMarkPanel
{
    private MudNumericField<decimal?>? _mark;

    [Parameter]
    [EditorRequired]
    public SecondMarkResponse Answer { get; set; } = default!;

    [Parameter]
    [EditorRequired]
    public SecondMarkEdit Edit { get; set; } = default!;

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

    public async Task FocusAsync()
    {
        if (_mark is not null)
        {
            await _mark.FocusAsync();
        }
    }

    private Task OnKeyDownAsync(KeyboardEventArgs args)
    {
        return args is { CtrlKey: true, Key: "Enter" } && !Busy ? SaveAndNext.InvokeAsync(Answer.AnswerId) : Task.CompletedTask;
    }
}
