using LE.SharedKernel.Features.ControlPlane.Billing;
using LE.SharedKernel.Features.ControlPlane.Billing.Dtos;
using Microsoft.AspNetCore.Components;

namespace LE.UI.Blazor.Features.ControlPlane.Billing.Dialogs;

/// <summary>Adds a price. Given an existing one, it starts from that price's model.</summary>
public partial class ProviderPriceDialog
{
    private string _provider = string.Empty;
    private string _model = string.Empty;
    private string _unit = BillingChoices.PaidUnits[0];
    private int _per = 1_000_000;
    private decimal _input;
    private decimal _output;
    private DateOnly? _from = Today;

    [Parameter]
    public ProviderPriceResponse? Current
    {
        get; set;
    }

    private static string Hint => "Prices are never edited. A new price applies to calls from its date, and calls already recorded keep the price they were made at.";

    protected override void OnInitialized()
    {
        if (Current is not { } price)
        {
            return;
        }

        (_provider, _model, _unit, _per, _input, _output) = (price.Provider, price.Model, price.Unit, price.PerQuantity, price.InputPrice, price.OutputPrice);
    }

    private Task SaveAsync()
    {
        return SubmitAsync<Guid>(HttpMethod.Post, "rates/provider-prices", new AddProviderPriceRequest(_provider, _model, _unit, _input, _output, _per, _from!.Value, Reason));
    }
}
