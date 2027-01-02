using LE.SharedKernel.Features.ControlPlane;
using LE.SharedKernel.Features.ControlPlane.Billing.Dtos;
using LE.UI.Blazor.Features.ControlPlane.Billing.Components;
using LE.UI.Blazor.Features.ControlPlane.Billing.Dialogs;
using LE.UI.Blazor.Features.IAM.Users.Contracts.Interfaces;
using LE.UI.Blazor.Features.Shared.BackendApi.Contracts.Interfaces;
using LE.UI.Blazor.Features.Shared.Messaging;
using Microsoft.AspNetCore.Components;
using MudBlazor;

namespace LE.UI.Blazor.Features.ControlPlane.Billing.Pages;

public partial class BillingAccountPage : IDisposable
{
    private static readonly string[] EndAction = ["Stop Paying"];

    private readonly CancellationTokenSource _lifetime = new();
    private BillingAccountDetailResponse? _detail;
    private BillingPeriodsPanel? _periods;
    private string? _error;
    private int _revision;

    [Parameter]
    public Guid Id
    {
        get; set;
    }

    [Inject]
    private IBackendApiClient Api { get; set; } = default!;

    [Inject]
    private IDialogService Dialogs { get; set; } = default!;

    [Inject]
    private IAuthSession Session { get; set; } = default!;

    private bool CanManage => Session.HasPermission(PlatformPermissions.ManageBillingPrices);

    protected override Task OnParametersSetAsync()
    {
        return _detail?.Account.Id == Id ? Task.CompletedTask : LoadAsync();
    }

    private async Task LoadAsync()
    {
        try
        {
            var result = await Api.SendAsync<BillingAccountDetailResponse>(HttpMethod.Get, $"api/v1/control-plane/billing/accounts/{Id}", cancellationToken: _lifetime.Token);
            _detail = result.IsSuccess ? result.Data : null;
            _error = result.IsSuccess ? null : UserMessageSanitizer.Normalize(result.Message, "The account could not be loaded.");
        }
        catch (OperationCanceledException) when (_lifetime.IsCancellationRequested)
        {
            // The page was closed while it was loading.
        }
    }

    private IEnumerable<(string Label, string Value)> Facts(BillingAccountResponse account)
    {
        yield return ("Billing Emails", string.Join(", ", account.BillingEmails));
        yield return ("KRA PIN", account.TaxPin ?? "Not Set");
        yield return ("Currency", account.Currency);
        yield return ("Billing Period", BillingText.PeriodKind(account.PeriodKind));
        yield return ("Payment Days", Presentation.Number(account.PaymentDays, "N0"));
        yield return ("Automatic Sending", account.AutomaticSending ? "On" : "Off");
        yield return ("Contract Ends", account.EndsOn is { } day ? Presentation.FormatDate(day) : "No End Date");
        yield return ("Current Plan", account.CurrentPlan ?? "None");
    }

    private Task EditAsync()
    {
        return OpenAsync("Edit Billing Account", new DialogParameters<BillingAccountDialog> { { dialog => dialog.Account, _detail!.Account } }, MaxWidth.Medium);
    }

    private Task SendStatementAsync()
    {
        return OpenAsync("Send Statement", new DialogParameters<StatementDialog> { { dialog => dialog.Account, _detail!.Account } });
    }

    private Task LinkAsync()
    {
        return OpenAsync("Add Workspace", new DialogParameters<BillingWorkspaceDialog> { { dialog => dialog.AccountId, Id } });
    }

    private Task AssignAsync()
    {
        return OpenAsync("Assign Price Plan", new DialogParameters<AssignPlanDialog> { { dialog => dialog.Account, _detail!.Account } });
    }

    private Task EndWorkspaceAsync(BillingWorkspaceResponse link)
    {
        return ConfirmAsync("Stop Paying For Workspace", $"Choose the last day this account pays for {link.Name}.", $"workspaces/{link.Id}/end", "Last Day");
    }

    private Task RemoveWorkspaceAsync(BillingWorkspaceResponse link)
    {
        return ConfirmAsync("Remove Workspace", $"Remove {link.Name} as if it was never on this account? To stop paying from a day, use Stop Paying instead.", $"workspaces/{link.Id}/remove");
    }

    private Task RemovePlanAsync(AccountPlanResponse plan)
    {
        return ConfirmAsync("Remove Price Plan", $"Remove {plan.PlanName}, added by mistake? To change the price later on, assign another plan instead.", $"plans/{plan.Id}/remove");
    }

    private Task ConfirmAsync(string title, string text, string path, string? dateLabel = null)
    {
        return OpenAsync(title, new DialogParameters<BillingReasonDialog>
        {
            { dialog => dialog.Text, text },
            { dialog => dialog.Path, $"accounts/{Id}/{path}" },
            { dialog => dialog.DateLabel, dateLabel }
        });
    }

    private async Task OpenAsync<TDialog>(string title, DialogParameters<TDialog> parameters, MaxWidth width = MaxWidth.Small)
        where TDialog : IComponent
    {
        var dialog = await Dialogs.ShowAsync<TDialog>(title, parameters, new DialogOptions { FullWidth = true, MaxWidth = width });

        if (await dialog.Result is not { Canceled: false } || _lifetime.IsCancellationRequested)
        {
            return;
        }

        await LoadAsync();
        _revision++;

        if (_periods is not null)
        {
            await _periods.RefreshAsync();
        }
    }

    public void Dispose()
    {
        _lifetime.Cancel();
        _lifetime.Dispose();
    }
}
