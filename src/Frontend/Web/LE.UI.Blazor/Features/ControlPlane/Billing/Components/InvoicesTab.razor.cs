using LE.SharedKernel.Features.ControlPlane.Billing.Dtos;
using Microsoft.AspNetCore.Components;

namespace LE.UI.Blazor.Features.ControlPlane.Billing.Components;

/// <summary>Invoices and credit notes of every client, or of one account.</summary>
public partial class InvoicesTab
{
    private string? _state;

    [Parameter]
    public Guid? AccountId
    {
        get; set;
    }

    [Inject]
    private NavigationManager Navigation { get; set; } = default!;

    protected override string Path => "invoices";

    protected override (string Key, string? Value)[] Filters => [("search", Search), ("state", _state), ("accountId", AccountId?.ToString())];

    private static string Address(InvoiceResponse invoice)
    {
        return $"/control-panel/billing/invoices/{invoice.Id}";
    }

    private Task ChangeStateAsync(string? state)
    {
        _state = state;
        return PageAsync(1);
    }
}
