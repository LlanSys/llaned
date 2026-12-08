using LE.SharedKernel.Dtos.Common;
using LE.SharedKernel.Features.Reporting.Marksheets.Dtos;
using LE.SharedKernel.Features.Reporting.Settings.Dtos;
using LE.UI.Rcl.Features.Reporting.Common;
using LE.UI.Rcl.Features.Reporting.Common.Services;
using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;
using MudBlazor;

namespace LE.UI.Rcl.Features.Reporting.Marksheets.Pages;

/// <summary>One course's results: the current draft, what counts towards it, and its issued copies.</summary>
public partial class MarksheetPage
{
    private MarksheetResponse? _sheet;
    private string? _error;
    private bool _busy;

    [Parameter]
    public Guid OfferingId
    {
        get; set;
    }

    [Inject]
    private IReportingClient Client { get; set; } = default!;

    [Inject]
    private IDialogService Dialogs { get; set; } = default!;

    [Inject]
    private IJSRuntime JS { get; set; } = default!;

    [Inject]
    private ISnackbar Snackbar { get; set; } = default!;

    private int NextVersion => _sheet is { Issued.Count: > 0 } ? _sheet.Issued[0].Version + 1 : 1;

    private bool CanIssueNow => _sheet is not null && _sheet.Rows.Any(row => row.Total is not null) && (_sheet.Issued.Count == 0 || _sheet.IsOutOfDate);

    protected override Task OnParametersSetAsync()
    {
        return LoadAsync();
    }

    private async Task LoadAsync()
    {
        var response = await Client.GetMarksheetAsync(OfferingId);

        if (response is { IsSuccess: true, Data: not null })
        {
            _sheet = response.Data;
            _error = null;
            return;
        }

        _error = ReportingUi.Message(response, "Could not load the marksheet.");

        if (_sheet is not null)
        {
            Snackbar.Add(_error, Severity.Warning);
        }
    }

    private async Task IssueAsync()
    {
        if (_sheet is null)
        {
            return;
        }

        var missing = _sheet.Rows.Count(row => row.Total is null);
        var text = missing == 0 ? "This saves a copy that cannot be changed." : $"Students without a result: {missing}. This saves a copy that cannot be changed.";

        if (await Dialogs.ShowMessageBoxAsync($"Issue Version {NextVersion}", text, yesText: "Issue", cancelText: "Cancel") == true)
        {
            await RunAsync(() => Client.IssueAsync(OfferingId, _sheet.Fingerprint), "Marksheet issued.");
        }
    }

    private Task SetExamAsync(MarksheetExamResponse exam)
    {
        return RunAsync(() => Client.SetExamIncludedAsync(OfferingId, exam.ExamId, !exam.Included), "Saved.");
    }

    private Task SaveWeightAsync(int catPercent)
    {
        return RunSettingsAsync(() => Client.SaveWeightingAsync(new SaveWeightingRequest
        {
            Scope = "Offering",
            TargetId = OfferingId,
            CatPercent = catPercent,
            RowVersion = _sheet?.OfferingWeighting?.RowVersion
        }));
    }

    private Task RemoveWeightAsync()
    {
        return _sheet?.OfferingWeighting is { } own ? RunSettingsAsync(() => Client.RemoveWeightingAsync(own.Id)) : Task.CompletedTask;
    }

    private async Task RunSettingsAsync(Func<Task<AppResponse<ReportingSettingsResponse>>> action)
    {
        _busy = true;
        var response = await action();
        await LoadAsync();
        _busy = false;

        if (response.IsSuccess)
        {
            Snackbar.Add("Saved.", Severity.Success);
        }
        else
        {
            Snackbar.Add(ReportingUi.Message(response, "Could not save."), Severity.Error);
        }
    }

    private async Task RunAsync(Func<Task<AppResponse<MarksheetResponse>>> action, string done)
    {
        _busy = true;
        var response = await action();

        if (response is { IsSuccess: true, Data: not null })
        {
            _sheet = response.Data;
            Snackbar.Add(done, Severity.Success);
        }
        else
        {
            Snackbar.Add(ReportingUi.Message(response, "Could not complete the step."), Severity.Error);

            if (ReportingUi.IsConflict(response))
            {
                await LoadAsync();
            }
        }

        _busy = false;
    }

    private async Task DownloadAsync(string format, int? version)
    {
        _busy = true;

        try
        {
            var response = await Client.GetFileAsync(OfferingId, format, version);

            if (!response.IsSuccess || response.Data is null)
            {
                Snackbar.Add(ReportingUi.Message(response, "The file could not be prepared. Please try again."), Severity.Error);
                return;
            }

            var name = $"{_sheet?.CourseCode} {_sheet?.TermName} {_sheet?.GroupCode} {(version is null ? "draft" : $"v{version}")}.{format}";
            await using var module = await JS.InvokeAsync<IJSObjectReference>("import", "./js/documentDownload.js");
            using var stream = new MemoryStream(response.Data.Content, writable: false);
            using var reference = new DotNetStreamReference(stream);
            await module.InvokeVoidAsync("download", name.Replace('/', '-'), response.Data.ContentType, reference);
        }
        catch (JSException)
        {
            Snackbar.Add("The download could not start. Please try again.", Severity.Error);
        }
        finally
        {
            _busy = false;
        }
    }
}
