using LE.SharedKernel.Features.ControlPlane.Billing.Dtos;
using Microsoft.AspNetCore.Components;

namespace LE.UI.Blazor.Features.ControlPlane.Billing.Dialogs;

/// <summary>Confirms a change that needs only a reason. With a date label it ends something on a day instead.</summary>
public partial class BillingReasonDialog
{
    private DateOnly? _date;

    [Parameter]
    public string? Text
    {
        get; set;
    }

    [Parameter]
    [EditorRequired]
    public string Path { get; set; } = string.Empty;

    [Parameter]
    public string? DateLabel
    {
        get; set;
    }

    private Task SaveAsync()
    {
        return SubmitAsync<object>(HttpMethod.Post, Path, _date is { } day ? new EndBillingWorkspaceRequest(day, Reason) : new BillingReasonRequest(Reason));
    }
}
