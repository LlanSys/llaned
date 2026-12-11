using LE.UI.Rcl.Features.Review.Common;
using LE.UI.Rcl.Features.Review.Offline.Model;
using LE.UI.Rcl.Features.Review.Offline.Services;
using Microsoft.AspNetCore.Components;

namespace LE.UI.Rcl.Features.Review.Offline.Pages;

/// <summary>
/// Opened by Take Offline on the online batch page with a one-time code. The code is exchanged for this device first,
/// because it works only for a minute; then the lecturer sets a PIN (first time) or enters it, and the batch and its page
/// images download into the encrypted store.
/// </summary>
public partial class OfflineTakePage
{
    private static readonly Dictionary<string, object> PinAttributes = new()
    {
        ["inputmode"] = "numeric",
        ["autocomplete"] = "new-password"
    };

    private Step _step = Step.Loading;
    private string? _code;
    private Guid _workspace;
    private OfflineExchange? _exchange;
    private OfflineDownloadProgress? _progress;
    private string? _pin;
    private string? _confirm;
    private string? _error;
    private bool _busy;

    private enum Step
    {
        Loading,
        Unlock,
        SetPin,
        Working,
        Failed
    }

    [SupplyParameterFromQuery(Name = "code")]
    public string? Code
    {
        get; set;
    }

    [SupplyParameterFromQuery(Name = "workspace")]
    public Guid? Workspace
    {
        get; set;
    }

    [Inject]
    private IOfflineMarking Offline { get; set; } = default!;

    [Inject]
    private NavigationManager Navigation { get; set; } = default!;

    protected override async Task OnInitializedAsync()
    {
        _code = Code;
        _workspace = Workspace ?? Guid.Empty;

        if (string.IsNullOrWhiteSpace(_code) || _workspace == Guid.Empty)
        {
            Fail("Open this page with Take Offline on a batch's page in Review.");
            return;
        }

        // The code is single use: keep it out of the address bar and the history.
        Navigation.NavigateTo("/marking/take", replace: true);
        await Offline.StartAsync();
        var status = await Offline.GetStatusAsync();

        if (status.HasPin && !status.Unlocked)
        {
            _step = Step.Unlock;
            return;
        }

        await ExchangeAsync();
    }

    private async Task ExchangeAsync()
    {
        _step = Step.Loading;
        var (exchange, error) = await Offline.ExchangeAsync(_code!, _workspace);

        if (exchange is null)
        {
            Fail(error ?? "The batch could not be taken offline.");
            return;
        }

        _exchange = exchange;

        if (Offline.IsUnlocked)
        {
            await DownloadAsync();
        }
        else
        {
            _step = Step.SetPin;
        }
    }

    private async Task SetPinAsync()
    {
        _error = OfflinePin.Check(_pin, _confirm);

        if (_error is not null || _busy)
        {
            return;
        }

        _busy = true;
        var outcome = await Offline.SetPinAsync(_pin!);
        _busy = false;
        _pin = null;
        _confirm = null;

        if (!outcome.Succeeded)
        {
            _error = outcome.Error;
            return;
        }

        await DownloadAsync();
    }

    private async Task DownloadAsync()
    {
        _step = Step.Working;
        var added = await Offline.AddAsync(_exchange!);

        if (!added.Succeeded)
        {
            Fail(added.Error ?? "The batch could not be stored on this device.");
            return;
        }

        var progress = new Progress<OfflineDownloadProgress>(step =>
        {
            _progress = step;
            StateHasChanged();
        });

        var outcome = await Offline.DownloadAsync(_exchange!.CheckoutId, progress, CancellationToken.None);

        if (!outcome.Succeeded)
        {
            Fail(outcome.Error ?? "The batch could not be downloaded.");
            return;
        }

        Navigation.NavigateTo(ReviewLinks.Offline.Batch(_exchange.BatchReviewId));
    }

    private void Fail(string error)
    {
        _error = error;
        _step = Step.Failed;
    }

    private void GoToReview()
    {
        Navigation.NavigateTo("/review", forceLoad: true);
    }
}
