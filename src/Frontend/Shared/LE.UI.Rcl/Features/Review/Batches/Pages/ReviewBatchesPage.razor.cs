using LE.SharedKernel.Features.Review;
using LE.SharedKernel.Features.Review.Batches.Dtos;
using LE.UI.Rcl.Features.AcademicRegistry.Common.Services;
using LE.UI.Rcl.Features.Review.Common;
using LE.UI.Rcl.Features.Review.Common.Services;
using Microsoft.AspNetCore.Components;
using MudBlazor;

namespace LE.UI.Rcl.Features.Review.Batches.Pages;

/// <summary>Graded batches with their review status and progress. Batches waiting for the user to moderate come first.</summary>
public partial class ReviewBatchesPage
{
    private IReadOnlyList<ReviewBatchSummaryResponse> _items = [];
    private IReadOnlyList<ReviewBatchSummaryResponse> _filtered = [];
    private string? _status;
    private int _page = 1;
    private bool _loading;

    [Inject]
    private IReviewClient Client { get; set; } = default!;

    [Inject]
    private IAcademicPresentation Presentation { get; set; } = default!;

    [Inject]
    private ISnackbar Snackbar { get; set; } = default!;

    [Inject]
    private IAcademicAccess Access { get; set; } = default!;

    /// <summary>Review managers see every offline copy and the block list.</summary>
    private bool CanManageOffline => Access.Can(ReviewAccess.ManageAll);

    private IEnumerable<ReviewBatchSummaryResponse> PageItems => _filtered.Skip((_page - 1) * Presentation.PageSize).Take(Presentation.PageSize);

    protected override Task OnInitializedAsync()
    {
        return LoadAsync();
    }

    private async Task LoadAsync()
    {
        _loading = true;
        var response = await Client.GetBatchesAsync();
        _loading = false;

        if (response.IsSuccess)
        {
            _items = response.Data ?? [];
            Filter(_status);
        }
        else
        {
            Snackbar.Add(ReviewUi.Message(response, "Could not load the batches."), Severity.Warning);
        }
    }

    private void Filter(string? status)
    {
        _status = status;
        _page = 1;
        _filtered = _items.Where(item => string.IsNullOrEmpty(status) || item.Status == status).OrderByDescending(item => item.WaitsForYou).ToList();
    }
}
