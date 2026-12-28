using LE.SharedKernel.Features.ControlPlane.Billing;
using LE.SharedKernel.Features.ControlPlane.Billing.Dtos;
using Microsoft.AspNetCore.Components;

namespace LE.UI.Blazor.Features.ControlPlane.Billing.Dialogs;

/// <summary>Adds a price plan, or publishes a new version of one.</summary>
public partial class PricePlanDialog
{
    private string _name = string.Empty;
    private string _model = BillingChoices.PerScript;
    private string _currency = BillingChoices.Currencies[0];
    private string _periodKind = BillingChoices.Month;
    private decimal _baseFee;
    private int _included;
    private decimal _extraPrice;
    private decimal? _minimum;
    private decimal? _markup;
    private decimal? _target;
    private TaxRateResponse? _tax;

    [Parameter]
    public PricePlanResponse? Plan
    {
        get; set;
    }

    private bool IsCostPlus => string.Equals(_model, BillingChoices.CostPlus, StringComparison.Ordinal);

    private string? Hint => Plan is null ? null : "A new version applies to clients you give the plan to from now on. Clients already on the plan keep their version.";

    /// <summary>A markup is added to the cost; a margin is the share of the price that is left. The two are easy to mix up.</summary>
    private string TargetHint => IsCostPlus && _markup is > 0
        ? $"A {Presentation.Number(_markup.Value, "0.#")}% markup leaves a {Presentation.Number(_markup.Value / (100m + _markup.Value) * 100m, "0.#")}% margin before shared costs."
        : "The margin report warns below this.";

    protected override void OnInitialized()
    {
        if (Plan is not { Versions: [var latest, ..] })
        {
            return;
        }

        var amounts = latest.Amounts;
        _model = Plan.Model;
        _baseFee = amounts.BaseFee;
        _included = amounts.IncludedScripts;
        _extraPrice = amounts.ExtraScriptPrice;
        _minimum = amounts.MinimumCharge;
        _markup = amounts.MarkupPercent;
        _target = amounts.TargetMarginPercent;
        _tax = amounts.TaxCode is { } code ? new TaxRateResponse(Guid.Empty, code, string.Empty, 0m, Today) : null;
    }

    private Task SaveAsync()
    {
        var amounts = new PricePlanAmounts(_baseFee, IsCostPlus ? 0 : _included, IsCostPlus ? 0m : _extraPrice, _minimum, IsCostPlus ? _markup : null, _target, _tax?.Code);
        return Plan is null
            ? SubmitAsync<Guid>(HttpMethod.Post, "plans", new CreatePricePlanRequest(_name, _currency, _periodKind, _model, amounts, Reason))
            : SubmitAsync<int>(HttpMethod.Post, $"plans/{Plan.Id}/versions", new PublishPricePlanVersionRequest(amounts, Plan.Versions[0].Number, Reason));
    }
}
