using LE.SharedKernel.Features.Grading.Runs.Dtos;
using LE.SharedKernel.Features.Grading.Scripts.Dtos;
using LE.UI.Rcl.Features.AcademicRegistry.Common.Services;
using LE.UI.Rcl.Features.Grading.Runs.Services;
using Microsoft.AspNetCore.Components;
using MudBlazor;

namespace LE.UI.Rcl.Features.Grading.Runs.Pages;

/// <summary>
/// One run: its scripts, the scripts that need review, and a summary of marks, model, tokens and cost. While the run is
/// queued or running the page refreshes itself, so marks appear as the worker grades each script.
/// </summary>
public partial class GradingRunPage : IAsyncDisposable
{
    private static readonly TimeSpan RefreshInterval = TimeSpan.FromSeconds(5);
    private readonly CancellationTokenSource _lifetime = new();
    private GradingRunDetailResponse? _run;
    private IReadOnlyList<ScriptGradeSummaryResponse> _review = [];
    private Task? _refreshTask;
    private bool _busy;

    [Parameter]
    public Guid RunId
    {
        get; set;
    }

    [Inject]
    private IGradingClient Client { get; set; } = default!;

    [Inject]
    private IAcademicAccess Access { get; set; } = default!;

    [Inject]
    private IAcademicPresentation Presentation { get; set; } = default!;

    [Inject]
    private ISnackbar Snackbar { get; set; } = default!;

    protected override Task OnParametersSetAsync()
    {
        return LoadAsync();
    }

    private double BarValue(int count)
    {
        var most = _run?.Distribution.Count > 0 ? _run.Distribution.Max(bucket => bucket.Count) : 0;
        return most == 0 ? 0 : count * 100d / most;
    }

    private async Task LoadAsync()
    {
        var response = await Client.GetRunAsync(RunId);

        if (response.IsSuccess && response.Data is not null)
        {
            Apply(response.Data);
        }
        else
        {
            Snackbar.Add(response.Message ?? "Could not load the run.", Severity.Warning);
        }
    }

    private void Apply(GradingRunDetailResponse run)
    {
        _run = run;
        _review = run.Scripts.Where(script => script.Status is "NeedsReview" or "Failed").ToList();

        if (IsInProgress && _refreshTask is null && !_lifetime.IsCancellationRequested)
        {
            _refreshTask = RefreshWhileInProgressAsync();
        }
    }

    private bool IsInProgress => _run?.Run.Status is "Queued" or "Running";

    private async Task RefreshWhileInProgressAsync()
    {
        using var timer = new PeriodicTimer(RefreshInterval);

        try
        {
            while (IsInProgress && await timer.WaitForNextTickAsync(_lifetime.Token))
            {
                await InvokeAsync(async () =>
                {
                    var response = await Client.GetRunAsync(RunId);

                    if (response.IsSuccess && response.Data is not null)
                    {
                        _run = response.Data;
                        _review = response.Data.Scripts.Where(script => script.Status is "NeedsReview" or "Failed").ToList();
                        StateHasChanged();
                    }
                });
            }
        }
        catch (OperationCanceledException) when (_lifetime.IsCancellationRequested)
        {
        }
        finally
        {
            _refreshTask = null;
        }
    }

    public async ValueTask DisposeAsync()
    {
        await _lifetime.CancelAsync();

        if (_refreshTask is not null)
        {
            await _refreshTask;
        }

        _lifetime.Dispose();
        GC.SuppressFinalize(this);
    }

    private async Task CancelAsync()
    {
        _busy = true;
        var response = await Client.CancelRunAsync(RunId);
        _busy = false;
        Report(response.IsSuccess, response.Message, "Run cancelled.", "Could not cancel the run.");

        if (response.IsSuccess && response.Data is not null)
        {
            Apply(response.Data);
        }
    }

    private async Task ResumeAsync()
    {
        _busy = true;
        var response = await Client.ResumeRunAsync(RunId);
        _busy = false;
        Report(response.IsSuccess, response.Message, "Run resumed.", "Could not resume the run.");

        if (response.IsSuccess && response.Data is not null)
        {
            Apply(response.Data);
        }
    }

    private void Report(bool success, string? message, string done, string failed)
    {
        Snackbar.Add(message ?? (success ? done : failed), success ? Severity.Success : Severity.Error);
    }
}
