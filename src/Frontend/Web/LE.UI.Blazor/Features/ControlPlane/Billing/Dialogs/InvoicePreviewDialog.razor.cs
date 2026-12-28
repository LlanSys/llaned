using LE.SharedKernel.Features.ControlPlane.Billing.Dtos;
using LE.UI.Blazor.Features.Shared.BackendApi.Contracts.Interfaces;
using LE.UI.Blazor.Features.Shared.Messaging;
using Microsoft.AspNetCore.Components;
using MudBlazor;

namespace LE.UI.Blazor.Features.ControlPlane.Billing.Dialogs;

public partial class InvoicePreviewDialog : IDisposable
{
    private readonly CancellationTokenSource _lifetime = new();
    private InvoiceCalculationResponse? _calculation;
    private string? _error;

    [CascadingParameter]
    private IMudDialogInstance Dialog { get; set; } = default!;

    [Inject]
    private IBackendApiClient Api { get; set; } = default!;

    [Parameter]
    [EditorRequired]
    public Guid AccountId
    {
        get; set;
    }

    [Parameter]
    [EditorRequired]
    public Guid PeriodId
    {
        get; set;
    }

    protected override async Task OnInitializedAsync()
    {
        try
        {
            var result = await Api.SendAsync<InvoiceCalculationResponse>(HttpMethod.Get, $"api/v1/control-plane/billing/accounts/{AccountId}/periods/{PeriodId}/calculation",
                cancellationToken: _lifetime.Token);

            _calculation = result.Data;
            _error = result.IsSuccess ? null : UserMessageSanitizer.Normalize(result.Message, "The charge could not be calculated.");
        }
        catch (OperationCanceledException) when (_lifetime.IsCancellationRequested)
        {
            // The dialog was closed while it was loading.
        }
    }

    public void Dispose()
    {
        _lifetime.Cancel();
        _lifetime.Dispose();
    }

    private void Close()
    {
        Dialog.Cancel();
    }
}
