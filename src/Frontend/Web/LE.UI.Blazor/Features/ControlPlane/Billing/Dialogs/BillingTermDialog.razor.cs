using LE.SharedKernel.Features.ControlPlane.Billing.Dtos;
using Microsoft.AspNetCore.Components;

namespace LE.UI.Blazor.Features.ControlPlane.Billing.Dialogs;

public partial class BillingTermDialog
{
    private DateOnly? _startsOn;
    private DateOnly? _endsOn;

    [Parameter]
    [EditorRequired]
    public Guid AccountId
    {
        get; set;
    }

    [Parameter]
    public BillingPeriodResponse? Term
    {
        get; set;
    }

    protected override void OnInitialized()
    {
        _startsOn = Term?.StartsOn;
        _endsOn = Term?.EndsOn;
    }

    private Task SaveAsync()
    {
        var path = $"accounts/{AccountId}/periods";
        return SubmitAsync<Guid>(Term is null ? HttpMethod.Post : HttpMethod.Put, Term is null ? path : $"{path}/{Term.Id}", new SaveBillingTermRequest(_startsOn!.Value, _endsOn!.Value, Reason));
    }
}
