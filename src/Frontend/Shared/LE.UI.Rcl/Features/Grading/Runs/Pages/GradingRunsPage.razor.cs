using LE.SharedKernel.Features.Grading.Runs.Dtos;
using LE.UI.Rcl.Features.AcademicRegistry.Common.Services;
using LE.UI.Rcl.Features.Grading.Runs.Services;
using Microsoft.AspNetCore.Components;
using MudBlazor;

namespace LE.UI.Rcl.Features.Grading.Runs.Pages;

/// <summary>Grading runs on offerings the user grades, with one Grade Batch action that picks a ready batch.</summary>
public partial class GradingRunsPage
{
    private IReadOnlyList<GradingRunSummaryResponse> _items = [];
    private IReadOnlyList<GradableBatchResponse> _batches = [];
    private Guid _batchId;
    private string? _status;
    private bool _starting;
    private int _page = 1;
    private int _total;
    private bool _loading;
    private bool _saving;

    [Inject]
    private IGradingClient Client { get; set; } = default!;

    [Inject]
    private IAcademicAccess Access { get; set; } = default!;

    [Inject]
    private IAcademicPresentation Presentation { get; set; } = default!;

    [Inject]
    private NavigationManager Navigation { get; set; } = default!;

    [Inject]
    private ISnackbar Snackbar { get; set; } = default!;

    protected override Task OnInitializedAsync()
    {
        return LoadAsync();
    }

    private static string BatchLabel(GradableBatchResponse batch)
    {
        var graded = batch.HasRun ? " · graded before" : string.Empty;
        return $"{batch.CourseCode} · {batch.ExamTitle} · {batch.TermName} · Group {batch.GroupCode} · {batch.ReadyScripts} scripts{graded}";
    }

    private async Task LoadAsync()
    {
        _loading = true;
        var response = await Client.GetRunsAsync(_status, _page, Presentation.PageSize);
        _loading = false;

        if (response.IsSuccess && response.Data is not null)
        {
            _items = response.Data.Items;
            _total = response.Data.TotalRecords;
            _page = response.Data.Page;
        }
        else
        {
            Snackbar.Add(response.Message ?? "Could not load grading runs.", Severity.Warning);
        }
    }

    private Task FilterAsync(string? status)
    {
        _status = status;
        _page = 1;
        return LoadAsync();
    }

    private Task PageAsync(int page)
    {
        _page = page;
        return LoadAsync();
    }

    private async Task BeginStartAsync()
    {
        var batches = await Client.GetGradableBatchesAsync();
        _batches = batches.Data ?? [];

        if (!batches.IsSuccess)
        {
            Snackbar.Add(batches.Message ?? "Batches ready for grading could not be listed.", Severity.Warning);
        }

        _batchId = _batches.FirstOrDefault(batch => !batch.HasRun)?.BatchId ?? Guid.Empty;
        _starting = true;
    }

    private async Task StartAsync()
    {
        _saving = true;
        var response = await Client.StartRunAsync(new StartGradingRunRequest { BatchId = _batchId });
        _saving = false;
        Snackbar.Add(response.Message ?? (response.IsSuccess ? "Grading queued." : "Could not start grading."),
            response.IsSuccess ? Severity.Success : Severity.Error);

        if (response.IsSuccess && response.Data is not null)
        {
            Navigation.NavigateTo($"/grading/runs/{response.Data.Run.Id}");
        }
    }
}
