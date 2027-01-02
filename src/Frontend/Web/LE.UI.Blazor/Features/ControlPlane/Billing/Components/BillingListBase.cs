using LE.SharedKernel.Features.ControlPlane;
using LE.SharedKernel.Features.ControlPlane.Billing.Dtos;
using LE.UI.Blazor.Features.ControlPlane.Billing.Dialogs;
using LE.UI.Blazor.Features.IAM.Users.Contracts.Interfaces;
using LE.UI.Blazor.Features.Shared.BackendApi;
using LE.UI.Blazor.Features.Shared.BackendApi.Contracts.Interfaces;
using LE.UI.Blazor.Features.Shared.Messaging;
using LE.UI.Blazor.Features.Shared.OrgSettings;
using Microsoft.AspNetCore.Components;
using MudBlazor;

namespace LE.UI.Blazor.Features.ControlPlane.Billing.Components;

/// <summary>A billing list that the API pages: loading, searching, paging and the dialogs that change it.</summary>
public abstract class BillingListBase<TItem> : ComponentBase, IDisposable
{
    protected const string Root = "api/v1/control-plane/billing/";

    private readonly CancellationTokenSource _lifetime = new();
    private IDialogReference? _openDialog;
    private int _loadVersion;
    private bool _disposed;

    [Inject]
    private protected IBackendApiClient Api { get; set; } = default!;

    [Inject]
    protected IAuthSession Session { get; set; } = default!;

    [Inject]
    private IDialogService Dialogs { get; set; } = default!;

    [Inject]
    private PresentationPreferences Preferences { get; set; } = default!;

    /// <summary>The list's address after the billing root.</summary>
    protected abstract string Path
    {
        get;
    }

    /// <summary>The permission that shows the list. Losing it empties the list at once.</summary>
    protected virtual string Permission => PlatformPermissions.ViewBilling;

    protected virtual (string Key, string? Value)[] Filters => [("search", Search)];

    protected bool CanManage => Session.HasPermission(PlatformPermissions.ManageBillingPrices);

    protected bool CanIssue => Session.HasPermission(PlatformPermissions.IssueInvoices);

    protected bool CanRecord => Session.HasPermission(PlatformPermissions.RecordPayments);

    protected IReadOnlyList<TItem> Items { get; private set; } = [];

    protected string Search { get; private set; } = string.Empty;

    protected string? Error
    {
        get; private set;
    }

    protected bool Loading { get; private set; } = true;

    protected int Page { get; private set; } = 1;

    protected int Total
    {
        get; private set;
    }

    protected override async Task OnInitializedAsync()
    {
        Session.AuthenticationChanged += OnAuthenticationChanged;
        await ReloadAsync();
    }

    /// <summary>Reads a page. Lists whose answer holds more than the items override this.</summary>
    protected virtual async Task<(BillingPage<TItem>? Page, string? Message)> ReadAsync(string query, CancellationToken cancellationToken)
    {
        var result = await Api.SendAsync<BillingPage<TItem>>(HttpMethod.Get, Root + Path + query, cancellationToken: cancellationToken);
        return (result.IsSuccess ? result.Data : null, result.Message);
    }

    protected async Task ReloadAsync()
    {
        var version = ++_loadVersion;
        Loading = true;

        try
        {
            var (page, message) = await ReadAsync(PagedQuery.For(Page, Preferences.PageSize, Filters), _lifetime.Token);

            if (_disposed || version != _loadVersion)
            {
                return;
            }

            Items = page?.Items ?? [];
            Total = page?.Total ?? 0;
            Page = page?.Page ?? 1;
            Error = page is null ? UserMessageSanitizer.Normalize(message, "The list could not be loaded.") : null;
        }
        catch (OperationCanceledException) when (_lifetime.IsCancellationRequested)
        {
            // The screen was closed while the list was loading.
        }
        finally
        {
            if (!_disposed && version == _loadVersion)
            {
                Loading = false;
            }
        }
    }

    protected Task SearchAsync(string value)
    {
        Search = value;
        return PageAsync(1);
    }

    protected Task PageAsync(int page)
    {
        Page = page;
        return ReloadAsync();
    }

    /// <summary>Opens a dialog and reloads the list when it saved something.</summary>
    protected async Task<bool> OpenAsync<TDialog>(string title, DialogParameters<TDialog>? parameters = null, MaxWidth width = MaxWidth.Small)
        where TDialog : IComponent
    {
        var dialog = await Dialogs.ShowAsync<TDialog>(title, parameters ?? [], new DialogOptions { FullWidth = true, MaxWidth = width });
        _openDialog = dialog;
        var result = await dialog.Result;
        _openDialog = null;

        if (_disposed || result is not { Canceled: false })
        {
            return false;
        }

        await ReloadAsync();
        return true;
    }

    /// <summary>Asks for a reason, and a last day where one is needed, before posting a change.</summary>
    protected Task<bool> ConfirmAsync(string title, string text, string path, string? dateLabel = null)
    {
        return OpenAsync(title, new DialogParameters<BillingReasonDialog>
        {
            { dialog => dialog.Text, text },
            { dialog => dialog.Path, path },
            { dialog => dialog.DateLabel, dateLabel }
        });
    }

    public void Dispose()
    {
        Dispose(true);
        GC.SuppressFinalize(this);
    }

    protected virtual void Dispose(bool disposing)
    {
        if (!disposing || _disposed)
        {
            return;
        }

        _disposed = true;
        Session.AuthenticationChanged -= OnAuthenticationChanged;
        _openDialog?.Close(DialogResult.Cancel());
        _lifetime.Cancel();
        _lifetime.Dispose();
    }

    private void OnAuthenticationChanged()
    {
        _ = InvokeAsync(() =>
        {
            if (_disposed)
            {
                return;
            }

            if (!Session.HasPermission(Permission))
            {
                ++_loadVersion;
                Items = [];
                Total = 0;
                Loading = false;
            }

            if (!CanManage && !CanIssue && !CanRecord)
            {
                _openDialog?.Close(DialogResult.Cancel());
            }

            StateHasChanged();
        });
    }
}
