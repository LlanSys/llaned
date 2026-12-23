using LE.SharedKernel.Features.Intake.Exceptions.Dtos;
using LE.UI.Rcl.Features.AcademicRegistry.Common.Services;
using LE.UI.Rcl.Features.Intake.Batches.Services;
using Microsoft.AspNetCore.Components;
using MudBlazor;

namespace LE.UI.Rcl.Features.Intake.Exceptions.Components;

/// <summary>The exception queue for one batch, or across every batch the user can take scripts for.</summary>
public partial class ExceptionList
{
    private IReadOnlyList<ExceptionQueueItemResponse> _items = [];
    private string _status = "Open";
    private int _page = 1;
    private int _total;
    private bool _loading;

    [Parameter]
    public Guid? BatchId
    {
        get; set;
    }

    [Inject]
    private IIntakeClient Client { get; set; } = default!;

    [Inject]
    private IAcademicPresentation Presentation { get; set; } = default!;

    [Inject]
    private ISnackbar Snackbar { get; set; } = default!;

    public async Task LoadAsync()
    {
        _loading = true;
        var response = await Client.GetExceptionsAsync(BatchId, _status, _page, Presentation.PageSize);
        _loading = false;

        if (response.IsSuccess && response.Data is not null)
        {
            _items = response.Data.Items;
            _total = response.Data.TotalRecords;
            _page = response.Data.Page;
        }
        else
        {
            Snackbar.Add(response.Message ?? "Could not load exceptions.", Severity.Warning);
        }

        StateHasChanged();
    }

    protected override Task OnInitializedAsync()
    {
        return LoadAsync();
    }

    private Task FilterAsync(string status)
    {
        _status = string.IsNullOrWhiteSpace(status) ? "Open" : status;
        _page = 1;
        return LoadAsync();
    }

    private Task PageAsync(int page)
    {
        _page = page;
        return LoadAsync();
    }
}
