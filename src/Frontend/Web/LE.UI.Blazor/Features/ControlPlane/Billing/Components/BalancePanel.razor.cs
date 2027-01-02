using LE.SharedKernel.Features.ControlPlane.Billing.Dtos;
using LE.UI.Blazor.Features.Shared.BackendApi.Contracts.Interfaces;
using LE.UI.Blazor.Features.Shared.Messaging;
using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;

namespace LE.UI.Blazor.Features.ControlPlane.Billing.Components;

/// <summary>What a client owes and has in credit, and the statements it was sent.</summary>
public sealed partial class BalancePanel : IDisposable
{
    private readonly CancellationTokenSource _lifetime = new();
    private AccountBalanceResponse? _balance;
    private string? _error;

    [Parameter]
    [EditorRequired]
    public Guid AccountId
    {
        get; set;
    }

    [Inject]
    private IBackendApiClient Api { get; set; } = default!;

    [Inject]
    private IJSRuntime JS { get; set; } = default!;

    protected override async Task OnInitializedAsync()
    {
        try
        {
            var result = await Api.SendAsync<AccountBalanceResponse>(HttpMethod.Get, $"api/v1/control-plane/billing/payments/balance/{AccountId}", cancellationToken: _lifetime.Token);
            _balance = result.IsSuccess ? result.Data : null;
            _error = result.IsSuccess ? null : UserMessageSanitizer.Normalize(result.Message, "The balance could not be loaded.");
        }
        catch (OperationCanceledException) when (_lifetime.IsCancellationRequested)
        {
            // The page was closed while it was loading.
        }
    }

    public void Dispose()
    {
        _lifetime.Cancel();
        _lifetime.Dispose();
    }

    private static IEnumerable<(string Label, decimal Value)> Facts(AccountBalanceResponse balance)
    {
        yield return ("Owed", balance.Owed);
        yield return ("Of That, Overdue", balance.Overdue);
        yield return ("Credit", balance.Credit);
    }

    private async Task DownloadAsync(BillingStatementResponse statement)
    {
        _error = await BillingPdf.DownloadAsync(Api, JS, $"payments/statements/{AccountId}/{statement.Id}", $"statement-{statement.StartsOn:yyyy-MM-dd}-to-{statement.EndsOn:yyyy-MM-dd}.pdf", _lifetime.Token);
    }
}
