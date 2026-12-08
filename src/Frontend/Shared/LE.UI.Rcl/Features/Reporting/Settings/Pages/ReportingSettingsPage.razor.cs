using LE.SharedKernel.Dtos.Common;
using LE.SharedKernel.Features.Reporting.Settings.Dtos;
using LE.UI.Rcl.Features.Reporting.Common;
using LE.UI.Rcl.Features.Reporting.Common.Services;
using Microsoft.AspNetCore.Components;
using MudBlazor;

namespace LE.UI.Rcl.Features.Reporting.Settings.Pages;

/// <summary>How CATs and exams are weighted, and which marks earn which grades.</summary>
public partial class ReportingSettingsPage
{
    private ReportingSettingsResponse? _settings;
    private string? _error;
    private bool _busy;

    [Inject]
    private IReportingClient Client { get; set; } = default!;

    [Inject]
    private ISnackbar Snackbar { get; set; } = default!;

    protected override async Task OnInitializedAsync()
    {
        var response = await Client.GetSettingsAsync();
        _settings = response.Data;
        _error = response.IsSuccess ? null : ReportingUi.Message(response, "Could not load the settings.");
    }

    private async Task<string?> SaveScaleAsync(SaveGradeScaleRequest request)
    {
        var response = await RunAsync(() => Client.SaveScaleAsync(request), notify: false);
        StateHasChanged();

        if (response.IsSuccess)
        {
            return null;
        }

        var message = ReportingUi.Message(response, "Could not save the grade scale.");

        // A conflict replaces what was being edited, so the message cannot go beside it.
        if (ReportingUi.IsConflict(response))
        {
            Snackbar.Add(message, Severity.Warning);
        }

        return message;
    }

    private Task RunAsync(Func<Task<AppResponse<ReportingSettingsResponse>>> action)
    {
        return RunAsync(action, notify: true);
    }

    private async Task<AppResponse<ReportingSettingsResponse>> RunAsync(Func<Task<AppResponse<ReportingSettingsResponse>>> action, bool notify)
    {
        _busy = true;
        var response = await action();

        if (response is { IsSuccess: true, Data: not null })
        {
            _settings = response.Data;
            Snackbar.Add("Saved.", Severity.Success);
        }
        else
        {
            if (notify)
            {
                Snackbar.Add(ReportingUi.Message(response, "Could not save."), Severity.Error);
            }

            if (ReportingUi.IsConflict(response))
            {
                var latest = await Client.GetSettingsAsync();
                _settings = latest.Data ?? _settings;
            }
        }

        _busy = false;
        return response;
    }
}
