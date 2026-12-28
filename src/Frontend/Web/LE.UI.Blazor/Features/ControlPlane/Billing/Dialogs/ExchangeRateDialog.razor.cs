using LE.SharedKernel.Features.ControlPlane.Billing.Dtos;

namespace LE.UI.Blazor.Features.ControlPlane.Billing.Dialogs;

public partial class ExchangeRateDialog
{
    private string _from = "USD";
    private string _to = "KES";
    private decimal _rate;
    private DateOnly? _asOf = Today;

    private Task SaveAsync()
    {
        return SubmitAsync<Guid>(HttpMethod.Post, "rates/exchange", new AddExchangeRateRequest(_from, _to, _rate, _asOf!.Value, Reason));
    }
}
