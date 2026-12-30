using LE.SharedKernel.Features.ControlPlane.Billing;
using LE.SharedKernel.Features.ControlPlane.Billing.Dtos;
using LE.UI.Blazor.Features.Shared.Messaging;
using Microsoft.AspNetCore.Components;

namespace LE.UI.Blazor.Features.ControlPlane.Billing.Dialogs;

/// <summary>Records money received or tax withheld. The amount is shared over the open invoices, oldest first, until staff change a share.</summary>
public partial class RecordPaymentDialog
{
    private AccountBalanceResponse? _balance;
    private List<Row> _rows = [];
    private string _method = BillingChoices.BankTransfer;
    private string _reference = string.Empty;
    private decimal? _amount;
    private DateOnly? _receivedOn = Today;
    private bool _sharedByHand;

    [Parameter]
    [EditorRequired]
    public Guid AccountId
    {
        get; set;
    }

    /// <summary>The invoice to pay first.</summary>
    [Parameter]
    public Guid? InvoiceId
    {
        get; set;
    }

    private bool IsTax => _method == BillingChoices.TaxWithheld;

    private decimal Rest => (_amount ?? 0m) - _rows.Sum(row => row.Amount ?? 0m);

    private bool CanSave => _balance is not null && _amount > 0 && Rest >= 0 && (!IsTax || Rest == 0) && _receivedOn is not null && !string.IsNullOrWhiteSpace(_reference);

    private string Hint => IsTax
        ? "The client paid this tax to KRA instead of to you. It settles the invoice like money does, with the certificate as proof."
        : "Record what arrived. An amount no invoice needs is kept as the client's credit and used on its next invoice.";

    private string ReferenceLabel => _method switch
    {
        BillingChoices.MobileMoney => "M-Pesa Code",
        BillingChoices.Cheque => "Bank And Cheque Number",
        BillingChoices.TaxWithheld => "Certificate Number",
        _ => "Bank Reference"
    };

    private string RestText => (Rest, IsTax) switch
    {
        ( < 0, _) => $"The invoices take {Presentation.Number(-Rest)} more than the amount.",
        ( > 0, true) => $"Share {Presentation.Number(Rest)} more. Withheld tax must belong to an invoice.",
        ( > 0, false) => $"{Presentation.Number(Rest)} is kept as credit.",
        _ => "The whole amount is used."
    };

    protected override async Task OnInitializedAsync()
    {
        var result = await Api.SendAsync<AccountBalanceResponse>(HttpMethod.Get, $"api/v1/control-plane/billing/payments/balance/{AccountId}");
        _balance = result.IsSuccess ? result.Data : null;
        Error = result.IsSuccess ? null : UserMessageSanitizer.Normalize(result.Message, "The open invoices could not be loaded.");
        _rows = [.. _balance?.OpenInvoices.OrderByDescending(invoice => invoice.Id == InvoiceId).Select(invoice => new Row(invoice)) ?? []];
    }

    private void ChangeMethod(string method)
    {
        _method = method;
    }

    private void ChangeAmount(decimal? amount)
    {
        _amount = amount;

        if (_sharedByHand)
        {
            return;
        }

        var left = amount ?? 0m;

        foreach (var row in _rows)
        {
            var share = Math.Min(left, row.Invoice.LeftToPay);
            row.Amount = share > 0 ? share : null;
            left -= share;
        }
    }

    private void ChangeShare(Row row, decimal? amount)
    {
        row.Amount = amount;
        _sharedByHand = true;
    }

    private Task SaveAsync()
    {
        return SubmitAsync<Guid>(HttpMethod.Post, "payments", new RecordPaymentRequest(AccountId, _method, _reference, _amount!.Value, _receivedOn!.Value,
            [.. _rows.Where(row => row.Amount > 0).Select(row => new PaymentAllocationRequest(row.Invoice.Id, row.Amount!.Value))]));
    }

    private sealed class Row(OpenInvoiceResponse invoice)
    {
        public OpenInvoiceResponse Invoice { get; } = invoice;

        public decimal? Amount
        {
            get; set;
        }
    }
}
