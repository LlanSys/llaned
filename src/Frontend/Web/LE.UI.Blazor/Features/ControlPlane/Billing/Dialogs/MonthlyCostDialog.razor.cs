using LE.SharedKernel.Features.ControlPlane.Billing;
using LE.SharedKernel.Features.ControlPlane.Billing.Dtos;
using Microsoft.AspNetCore.Components;

namespace LE.UI.Blazor.Features.ControlPlane.Billing.Dialogs;

public partial class MonthlyCostDialog
{
    private string _kind = BillingChoices.Shared;
    private string _name = string.Empty;
    private string _currency = "USD";
    private decimal _amount;
    private DateOnly? _month;

    [Parameter]
    public DateOnly Month
    {
        get; set;
    }

    [Parameter]
    public IReadOnlyList<string> Providers { get; set; } = [];

    private bool IsBill => string.Equals(_kind, BillingChoices.ProviderBill, StringComparison.Ordinal);

    protected override void OnInitialized()
    {
        _month = Month;
    }

    private Task SaveAsync()
    {
        return SubmitAsync<Guid>(HttpMethod.Post, "margins/monthly-costs", new RecordMonthlyCostRequest(_month!.Value, _kind, _name, _amount, _currency, Reason));
    }
}
