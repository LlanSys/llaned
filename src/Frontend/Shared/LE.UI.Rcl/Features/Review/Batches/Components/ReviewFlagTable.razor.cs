using LE.SharedKernel.Features.Review.Batches.Dtos;
using LE.UI.Rcl.Features.AcademicRegistry.Common.Services;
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

    /// <summary>Online or offline links, from the batch view.</summary>
    [CascadingParameter]
    public ReviewLinks? Links
    {
        get; set;
    }

    [Inject]
    private IAcademicPresentation Presentation { get; set; } = default!;

    private ReviewLinks Routes => Links ?? ReviewLinks.Online;

    private IEnumerable<ReviewFlagResponse> PageItems => Items.Skip((_page - 1) * Presentation.PageSize).Take(Presentation.PageSize);

    protected override void OnParametersSet()
    {
        _page = Math.Clamp(_page, 1, Math.Max(1, (int)Math.Ceiling(Items.Count / (double)Presentation.PageSize)));
    }
}
