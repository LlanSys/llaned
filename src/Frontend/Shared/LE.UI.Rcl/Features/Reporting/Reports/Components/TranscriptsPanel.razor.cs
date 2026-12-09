using LE.SharedKernel.Features.Reporting.Reports.Dtos;
using LE.UI.Rcl.Features.Reporting.Common;
using LE.UI.Rcl.Features.Reporting.Common.Services;
using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;
using MudBlazor;

namespace LE.UI.Rcl.Features.Reporting.Reports.Components;

/// <summary>Finds a student and downloads their transcript.</summary>
public partial class TranscriptsPanel
{
    /// <summary>The most students the API returns.</summary>
    private const int PageLimit = 25;

    private IReadOnlyList<ReportStudentResponse> _students = [];
    private string? _search;
    private bool _searched;
    private bool _loading;
    private bool _busy;

    [Inject]
    private IReportingClient Client { get; set; } = default!;

    [Inject]
    private IJSRuntime JS { get; set; } = default!;

    [Inject]
    private ISnackbar Snackbar { get; set; } = default!;

    private async Task SearchAsync(string? value)
    {
        _search = value;
        var text = value?.Trim() ?? string.Empty;

        if (text.Length < 2)
        {
            _students = [];
            _searched = false;
            _loading = false;
            return;
        }

        _loading = true;
        var response = await Client.FindStudentsAsync(text);

        // A slower answer to an older search must not replace a newer one.
        if (_search != value)
        {
            return;
        }

        _loading = false;

        if (response.IsSuccess)
        {
            _students = response.Data ?? [];
            _searched = true;
        }
        else
        {
            Snackbar.Add(ReportingUi.Message(response, "Could not load the students."), Severity.Warning);
        }
    }

    private async Task DownloadAsync(ReportStudentResponse student, bool gradesOnly)
    {
        _busy = true;
        await ReportingDownload.SaveAsync(JS, Snackbar, await Client.GetTranscriptAsync(student.Id, gradesOnly), $"{student.RegistrationNumber} transcript.pdf");
        _busy = false;
    }
}
