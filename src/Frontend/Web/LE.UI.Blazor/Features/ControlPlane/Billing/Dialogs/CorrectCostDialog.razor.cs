using LE.SharedKernel.Features.ControlPlane.Billing.Dtos;
using Microsoft.AspNetCore.Components;

namespace LE.UI.Blazor.Features.ControlPlane.Billing.Dialogs;

public partial class CorrectCostDialog
{
    private decimal _cost;
    private string _currency = "USD";

    [Parameter]
    [EditorRequired]
    public UsageCostResponse Entry { get; set; } = default!;

    private string Hint => $"{Entry.Workspace}, {Entry.Provider} {Entry.Model}, {Presentation.Format(Entry.OccurredAt)}. "
        + "The recorded entry stays as it is; a reversal and the right cost are added beside it.";

    protected override void OnInitialized()
    {
        _cost = Entry.Cost ?? 0m;
        _currency = Entry.Currency ?? _currency;
    }

    private Task SaveAsync()
    {
        return SubmitAsync<bool>(HttpMethod.Post, $"usage/costs/{Entry.Id}/correct", new CorrectUsageCostRequest(_cost, _currency, Reason));
    }
}
