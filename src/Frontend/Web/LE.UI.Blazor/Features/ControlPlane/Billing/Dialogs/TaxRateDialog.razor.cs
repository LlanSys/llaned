using LE.SharedKernel.Features.ControlPlane.Billing.Dtos;

namespace LE.UI.Blazor.Features.ControlPlane.Billing.Dialogs;

public partial class TaxRateDialog
{
    private string _code = string.Empty;
    private string _name = string.Empty;
    private decimal _percent;
    private DateOnly? _from = Today;

    private Task SaveAsync()
    {
        return SubmitAsync<Guid>(HttpMethod.Post, "rates/tax", new AddTaxRateRequest(_code, _name, _percent, _from!.Value, Reason));
    }
}
