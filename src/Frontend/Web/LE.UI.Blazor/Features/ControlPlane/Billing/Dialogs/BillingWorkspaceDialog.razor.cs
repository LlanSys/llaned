using LE.SharedKernel.Features.ControlPlane.Billing.Dtos;
using Microsoft.AspNetCore.Components;

namespace LE.UI.Blazor.Features.ControlPlane.Billing.Dialogs;

public partial class BillingWorkspaceDialog
{
    private BillingWorkspaceOption? _workspace;
    private DateOnly? _startsOn = Today;

    [Parameter]
    [EditorRequired]
    public Guid AccountId
    {
        get; set;
    }

    private Task SaveAsync()
    {
        return SubmitAsync<Guid>(HttpMethod.Post, $"accounts/{AccountId}/workspaces", new LinkBillingWorkspaceRequest(_workspace!.TenantId, _startsOn!.Value, Reason));
    }
}
