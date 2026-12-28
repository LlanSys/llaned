using LE.SharedKernel.Features.ControlPlane;
using LE.SharedKernel.Features.ControlPlane.Billing.Dtos;
using LE.UI.Blazor.Features.ControlPlane.Billing.Dialogs;
using MudBlazor;

namespace LE.UI.Blazor.Features.ControlPlane.Billing.Components;

public partial class PricePlansTab
{
    private static readonly string[] RetireAction = ["Retire Plan"];

    protected override string Path => "plans";

    private Task EditAsync(PricePlanResponse? plan)
    {
        return OpenAsync(plan is null ? "Add Price Plan" : "Publish A New Version", new DialogParameters<PricePlanDialog> { { dialog => dialog.Plan, plan } }, MaxWidth.Medium);
    }

    private Task ShowVersionsAsync(PricePlanResponse plan)
    {
        return OpenAsync($"Versions Of {plan.Name}", new DialogParameters<PlanVersionsDialog>
        {
            { dialog => dialog.Plan, plan },
            { dialog => dialog.ShowMargins, CanManage || Session.HasPermission(PlatformPermissions.ViewBillingMargins) }
        }, MaxWidth.Large);
    }

    private Task RetireAsync(PricePlanResponse plan)
    {
        return ConfirmAsync("Retire Price Plan", $"{plan.Name} can no longer be given to a client. Clients already on it stay on it.", $"plans/{plan.Id}/retire");
    }
}
