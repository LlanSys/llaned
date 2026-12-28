using LE.SharedKernel.Features.ControlPlane.Billing.Dtos;
using LE.UI.Blazor.Features.ControlPlane.Billing.Dialogs;
using Microsoft.AspNetCore.Components;
using MudBlazor;

namespace LE.UI.Blazor.Features.ControlPlane.Billing.Components;

public partial class AccountsTab
{
    [Inject]
    private NavigationManager Navigation { get; set; } = default!;

    protected override string Path => "accounts";

    private Task EditAsync(BillingAccountResponse? account)
    {
        return OpenAsync(account is null ? "Add Billing Account" : "Edit Billing Account", new DialogParameters<BillingAccountDialog> { { dialog => dialog.Account, account } }, MaxWidth.Medium);
    }
}
