using LE.SharedKernel.Features.ControlPlane;
using LE.SharedKernel.Features.ControlPlane.Billing.Dtos;
using LE.UI.Blazor.Features.ControlPlane.Billing.Dialogs;
using MudBlazor;

namespace LE.UI.Blazor.Features.ControlPlane.Billing.Components;

public partial class ProviderPricesTab
{
    private static readonly string[] NewPriceAction = ["Add A New Price"];

    protected override string Path => "rates/provider-prices";

    protected override string Permission => PlatformPermissions.ViewBillingMargins;

    private Task AddAsync(ProviderPriceResponse? current)
    {
        return OpenAsync("Add Provider Price", new DialogParameters<ProviderPriceDialog> { { dialog => dialog.Current, current } }, MaxWidth.Medium);
    }
}
