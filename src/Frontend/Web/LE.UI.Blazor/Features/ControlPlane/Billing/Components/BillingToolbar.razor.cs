using Microsoft.AspNetCore.Components;

namespace LE.UI.Blazor.Features.ControlPlane.Billing.Components;

public partial class BillingToolbar
{
    [Parameter]
    public string? Error
    {
        get; set;
    }

    [Parameter]
    public string? SearchLabel
    {
        get; set;
    }

    [Parameter]
    public string Search { get; set; } = string.Empty;

    [Parameter]
    public EventCallback<string> SearchChanged
    {
        get; set;
    }

    /// <summary>Null hides the button, for staff who may only read.</summary>
    [Parameter]
    public string? AddLabel
    {
        get; set;
    }

    [Parameter]
    public EventCallback OnAdd
    {
        get; set;
    }

    [Parameter]
    public RenderFragment? ChildContent
    {
        get; set;
    }
}
