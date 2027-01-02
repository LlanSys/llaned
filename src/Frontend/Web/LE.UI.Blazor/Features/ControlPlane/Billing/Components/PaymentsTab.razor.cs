using LE.SharedKernel.Features.ControlPlane.Billing.Dtos;
using LE.UI.Blazor.Features.ControlPlane.Billing.Dialogs;
using Microsoft.AspNetCore.Components;
using MudBlazor;

namespace LE.UI.Blazor.Features.ControlPlane.Billing.Components;

/// <summary>Payments, withheld tax and their reversals, of every client or of one account.</summary>
public partial class PaymentsTab
{
    private static readonly string[] ReverseAction = ["Reverse"];

    [Parameter]
    public Guid? AccountId
    {
        get; set;
    }

    [Parameter]
    public EventCallback OnChanged
    {
        get; set;
    }

    protected override string Path => "payments";

    protected override (string Key, string? Value)[] Filters => [("search", Search), ("accountId", AccountId?.ToString())];

    private async Task RecordAsync()
    {
        if (await OpenAsync("Record Payment", new DialogParameters<RecordPaymentDialog> { { dialog => dialog.AccountId, AccountId!.Value } }, MaxWidth.Medium))
        {
            await OnChanged.InvokeAsync();
        }
    }

    private async Task ReverseAsync(BillingPaymentResponse payment)
    {
        var text = $"Take back {payment.Currency} {Presentation.Number(payment.Amount)}, reference {payment.Reference}? A second entry cancels it, and the invoices it covered are owed again. The first entry stays in the list.";

        if (await ConfirmAsync("Reverse Payment", text, $"payments/{payment.Id}/reverse"))
        {
            await OnChanged.InvokeAsync();
        }
    }
}
