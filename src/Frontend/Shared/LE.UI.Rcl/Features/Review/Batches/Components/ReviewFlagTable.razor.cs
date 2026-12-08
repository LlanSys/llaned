using LE.SharedKernel.Features.Review.Batches.Dtos;
using LE.UI.Rcl.Features.Review.Common;
using Microsoft.AspNetCore.Components;

namespace LE.UI.Rcl.Features.Review.Batches.Components;

/// <summary>Flagged answers still to settle across the batch.</summary>
public partial class ReviewFlagTable
{
    private int _page = 1;

    [Parameter]
    [EditorRequired]
    public IReadOnlyList<ReviewFlagResponse> Items { get; set; } = [];

    private IEnumerable<ReviewFlagResponse> PageItems => Items.Skip((_page - 1) * ReviewUi.PageSize).Take(ReviewUi.PageSize);

    protected override void OnParametersSet()
    {
        _page = Math.Clamp(_page, 1, Math.Max(1, (int)Math.Ceiling(Items.Count / (double)ReviewUi.PageSize)));
    }
}
