using LE.UI.Rcl.Features.Review.Offline.Services;
using Microsoft.AspNetCore.Components;

namespace LE.UI.Rcl.Features.Review.Offline.Components;

/// <summary>
/// Every offline screen sits behind this: the offline banner, then the PIN. The store opens with the PIN and stays open
/// until the page is closed; there is no sign-in offline.
/// </summary>
public partial class OfflineGate : IDisposable
{
    private static readonly Dictionary<string, object> PinAttributes = new()
    {
        ["inputmode"] = "numeric",
        ["autocomplete"] = "current-password"
    };

    private OfflineDeviceStatus? _status;
    private string? _pin;
    private string? _error;
    private bool _busy;
    private bool _wiped;

    [Parameter]
    public RenderFragment? ChildContent
    {
        get; set;
    }

    /// <summary>A line above the PIN, for example that a link is waiting.</summary>
    [Parameter]
    public string? Hint
    {
        get; set;
    }

    /// <summary>Raised once the store is open.</summary>
    [Parameter]
    public EventCallback Unlocked
    {
        get; set;
    }

    [Inject]
    private IOfflineMarking Offline { get; set; } = default!;

    [Inject]
    private NavigationManager Navigation { get; set; } = default!;

    public void Dispose()
    {
        Offline.Changed -= OnChanged;
        GC.SuppressFinalize(this);
    }

    protected override async Task OnInitializedAsync()
    {
        Offline.Changed += OnChanged;
        await Offline.StartAsync();
        _status = await Offline.GetStatusAsync();
    }

    private void OnChanged()
    {
        _ = InvokeAsync(async () =>
        {
            // The store can close underneath the page: the last batch left the device, or five wrong PINs.
            if (_status?.Unlocked == true && !Offline.IsUnlocked)
            {
                _status = await Offline.GetStatusAsync();
            }

            StateHasChanged();
        });
    }

    private async Task UnlockAsync()
    {
        if (_busy || string.IsNullOrEmpty(_pin))
        {
            return;
        }

        _busy = true;
        _error = null;
        var result = await Offline.UnlockAsync(_pin);
        _busy = false;
        _pin = null;

        if (result.Unlocked)
        {
            _status = await Offline.GetStatusAsync();
            await Unlocked.InvokeAsync();
            return;
        }

        _wiped = result.Wiped;
        _error = result.Wiped ? null : result.AttemptsLeft == 1 ? "Wrong PIN. One try left." : $"Wrong PIN. {result.AttemptsLeft} tries left.";
        _status = await Offline.GetStatusAsync();
    }

    private void GoToReview()
    {
        Navigation.NavigateTo("/review", forceLoad: true);
    }
}
