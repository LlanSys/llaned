using System.Globalization;
using LE.SharedKernel.Features.ControlPlane;
using LE.SharedKernel.Features.ControlPlane.Billing.Dtos;
using LE.UI.Blazor.Features.ControlPlane.Billing.Dialogs;
using MudBlazor;

namespace LE.UI.Blazor.Features.ControlPlane.Billing.Components;

/// <summary>Every paid call with its cost. The ones that need attention have no price, or never reported back.</summary>
public partial class UsageCostsTab
{
    private DateOnly? _month;
    private bool _needsAttention;

    protected override string Path => "usage/costs";

    protected override string Permission => PlatformPermissions.ViewBillingMargins;

    protected override (string Key, string? Value)[] Filters =>
    [
        ("search", Search),
        ("month", _month?.ToString("O", CultureInfo.InvariantCulture)),
        ("needsAttention", _needsAttention ? "true" : null)
    ];

    private Task ChangeMonthAsync(DateOnly? month)
    {
        _month = month;
        return PageAsync(1);
    }

    private Task ChangeAttentionAsync(bool value)
    {
        _needsAttention = value;
        return PageAsync(1);
    }

    private Task CorrectAsync(UsageCostResponse entry)
    {
        return OpenAsync("Correct A Cost", new DialogParameters<CorrectCostDialog> { { dialog => dialog.Entry, entry } });
    }
}
