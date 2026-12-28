using Microsoft.AspNetCore.Components;

namespace LE.UI.Blazor.Features.ControlPlane.Billing.Components;

/// <summary>Who changed billing data and why, for one account or for everything.</summary>
public partial class BillingHistoryTab
{
    [Parameter]
    public Guid? AccountId
    {
        get; set;
    }

    protected override string Path => "history";

    protected override (string Key, string? Value)[] Filters => [("accountId", AccountId?.ToString())];
}
