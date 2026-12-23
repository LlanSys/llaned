using LE.SharedKernel.Features.Review.Batches.Dtos;
using LE.UI.Rcl.Features.AcademicRegistry.Common.Services;
using LE.UI.Rcl.Features.Review.Common;
using LE.UI.Rcl.Features.Review.Common.Services;
using Microsoft.AspNetCore.Components;
using MudBlazor;

namespace LE.UI.Rcl.Features.Review.Batches.Components;

/// <summary>Who did what to the batch, newest first. It reloads whenever the batch does.</summary>
public partial class ReviewHistoryPanel
{
    private ReviewBatchDetailResponse? _loadedFor;
    private IReadOnlyList<ReviewActionResponse> _items = [];
    private IReadOnlyDictionary<string, AcademicUser> _users = new Dictionary<string, AcademicUser>();
    private int _page = 1;
    private int _total;
    private bool _loading;

    [Parameter]
    [EditorRequired]
    public ReviewBatchDetailResponse Batch { get; set; } = default!;

    [Inject]
    private IReviewClient Client { get; set; } = default!;

    [Inject]
    private IAcademicUserDirectory Users { get; set; } = default!;

    [Inject]
    private IAcademicPresentation Presentation { get; set; } = default!;

    [Inject]
    private ISnackbar Snackbar { get; set; } = default!;

    protected override async Task OnParametersSetAsync()
    {
        if (!ReferenceEquals(_loadedFor, Batch))
        {
            _loadedFor = Batch;
            await LoadAsync(1);
        }
    }

    private async Task LoadAsync(int page)
    {
        _loading = true;
        var response = await Client.GetHistoryAsync(Batch.Summary.Id, page, Presentation.PageSize);
        _loading = false;

        if (!response.IsSuccess || response.Data is null)
        {
            Snackbar.Add(ReviewUi.Message(response, "Could not load the history."), Severity.Warning);
            return;
        }

        _items = response.Data.Items;
        _page = response.Data.Page;
        _total = response.Data.TotalRecords;
        _users = await Users.ResolveAsync(_items.Select(item => item.UserId).Distinct(StringComparer.Ordinal).ToList(), CancellationToken.None);
    }

    private string Name(string userId)
    {
        return _users.TryGetValue(userId, out var user) ? user.DisplayName : "Workspace user";
    }
}
