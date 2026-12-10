using LE.SharedKernel.Features.Reporting.Reports.Dtos;
using LE.UI.Rcl.Features.Reporting.Common;
using LE.UI.Rcl.Features.Reporting.Common.Services;
using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;
using MudBlazor;

namespace LE.UI.Rcl.Features.Reporting.Reports.Components;

/// <summary>Downloads one programme's results in a term.</summary>
public partial class ConsolidatedPanel
{
    private Guid? _programmeId;
    private Guid? _termId;
    private bool _busy;

    [Parameter, EditorRequired]
    public ReportChoicesResponse Choices { get; set; } = default!;

    [Inject]
    private IReportingClient Client { get; set; } = default!;

    [Inject]
    private IJSRuntime JS { get; set; } = default!;

    [Inject]
    private ISnackbar Snackbar { get; set; } = default!;

    private bool CanDownload => !_busy && _programmeId is not null && _termId is not null;

    private async Task DownloadAsync(string format)
    {
        if (_programmeId is not { } programmeId || _termId is not { } termId)
        {
            return;
        }

        _busy = true;
        // The choice reads "Code · Name"; the code alone keeps the file name short.
        var programme = Choices.Programmes.First(item => item.Id == programmeId).Name.Split(" · ")[0];
        var term = Choices.Terms.First(item => item.Id == termId).Name;
        await ReportingDownload.SaveAsync(JS, Snackbar, await Client.GetConsolidatedAsync(programmeId, termId, format), $"{programme} {term}.{format}");
        _busy = false;
    }
}
