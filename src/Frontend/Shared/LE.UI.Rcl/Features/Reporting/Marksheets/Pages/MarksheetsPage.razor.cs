using LE.SharedKernel.Features.Reporting.Reports.Dtos;
using LE.UI.Rcl.Features.Reporting.Common;
using LE.UI.Rcl.Features.Reporting.Common.Services;
using Microsoft.AspNetCore.Components;
using MudBlazor;

namespace LE.UI.Rcl.Features.Reporting.Marksheets.Pages;

/// <summary>Course marksheets, and reports across courses for users who may run them.</summary>
public partial class MarksheetsPage
{
    private ReportChoicesResponse? _choices;

    [Inject]
    private IReportingClient Client { get; set; } = default!;

    [Inject]
    private ISnackbar Snackbar { get; set; } = default!;

    protected override async Task OnInitializedAsync()
    {
        var response = await Client.GetReportChoicesAsync();

        if (!response.IsSuccess)
        {
            Snackbar.Add(ReportingUi.Message(response, "Could not load the reports."), Severity.Warning);
        }

        // The course list still works without the reports.
        _choices = response.Data ?? new ReportChoicesResponse(false, [], []);
    }
}
