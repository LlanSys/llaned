using Microsoft.AspNetCore.Components;

namespace LE.UI.Blazor.Features.ControlPlane.Billing.Dialogs;

/// <summary>Confirms an action on an invoice, with a reason or a tax reference where it needs one.</summary>
public partial class InvoiceActionDialog
{
    private string? _reference;

    [Parameter]
    [EditorRequired]
    public string Text { get; set; } = string.Empty;

    [Parameter]
    [EditorRequired]
    public string Path { get; set; } = string.Empty;

    [Parameter]
    [EditorRequired]
    public string SaveText { get; set; } = string.Empty;

    [Parameter]
    public string? Warning
    {
        get; set;
    }

    [Parameter]
    public bool AsksReason
    {
        get; set;
    }

    [Parameter]
    public bool AsksReference
    {
        get; set;
    }

    /// <summary>Makes the request from the reason and the reference.</summary>
    [Parameter]
    public Func<string, string?, object> Body { get; set; } = (_, _) => new { };

    private Task SaveAsync()
    {
        return SubmitAsync<object>(HttpMethod.Post, Path, Body(Reason, _reference));
    }
}
