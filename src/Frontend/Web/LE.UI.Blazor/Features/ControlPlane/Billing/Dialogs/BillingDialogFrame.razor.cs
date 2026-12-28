using Microsoft.AspNetCore.Components;

namespace LE.UI.Blazor.Features.ControlPlane.Billing.Dialogs;

/// <summary>The shell of a billing dialog. Every change needs a reason, or the source of a rate or price, unless the action explains itself.</summary>
public partial class BillingDialogFrame
{
    [Parameter]
    public string? Text
    {
        get; set;
    }

    [Parameter]
    public string? Error
    {
        get; set;
    }

    [Parameter]
    public bool Saving
    {
        get; set;
    }

    [Parameter]
    public bool CanSave { get; set; } = true;

    [Parameter]
    public bool AsksReason { get; set; } = true;

    [Parameter]
    public string SaveText { get; set; } = "Save";

    /// <summary>The reason field holds where a figure was read instead.</summary>
    [Parameter]
    public bool IsSource
    {
        get; set;
    }

    [Parameter]
    public string Reason { get; set; } = string.Empty;

    [Parameter]
    public EventCallback<string> ReasonChanged
    {
        get; set;
    }

    [Parameter]
    public EventCallback OnSave
    {
        get; set;
    }

    [Parameter]
    public EventCallback OnCancel
    {
        get; set;
    }

    [Parameter]
    public RenderFragment? ChildContent
    {
        get; set;
    }

    private string ReasonLabel => IsSource ? "Source, Such As The Page It Was Read From" : "Reason For This Change";
}
