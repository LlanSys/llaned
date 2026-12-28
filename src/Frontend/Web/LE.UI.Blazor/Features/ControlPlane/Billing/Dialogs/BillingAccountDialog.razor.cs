using LE.SharedKernel.Features.ControlPlane.Billing;
using LE.SharedKernel.Features.ControlPlane.Billing.Dtos;
using Microsoft.AspNetCore.Components;

namespace LE.UI.Blazor.Features.ControlPlane.Billing.Dialogs;

public partial class BillingAccountDialog
{
    private string _name = string.Empty;
    private string _pin = string.Empty;
    private string _emails = string.Empty;
    private string _currency = BillingChoices.Currencies[0];
    private string _periodKind = BillingChoices.Month;
    private int _paymentDays = 30;
    private bool _automatic;
    private DateOnly? _endsOn;

    [Parameter]
    public BillingAccountResponse? Account
    {
        get; set;
    }

    protected override void OnInitialized()
    {
        if (Account is not { } account)
        {
            return;
        }

        _name = account.LegalName;
        _pin = account.TaxPin ?? string.Empty;
        _emails = string.Join(", ", account.BillingEmails);
        _currency = account.Currency;
        _periodKind = account.PeriodKind;
        _paymentDays = account.PaymentDays;
        _automatic = account.AutomaticSending;
        _endsOn = account.EndsOn;
    }

    private Task SaveAsync()
    {
        var emails = _emails.Split([',', ';', ' '], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        var request = new SaveBillingAccountRequest(_name, _pin, emails, _currency, _periodKind, _paymentDays, _automatic, _endsOn, Reason, Account?.Version);
        return SubmitAsync<Guid>(Account is null ? HttpMethod.Post : HttpMethod.Put, Account is null ? "accounts" : $"accounts/{Account.Id}", request);
    }
}
