using LE.SharedKernel.Features.Review.Batches.Dtos;
using LE.UI.Rcl.Features.AcademicRegistry.Common.Services;
using LE.UI.Rcl.Features.Review.Common;
using Microsoft.AspNetCore.Components;

namespace LE.UI.Rcl.Features.Review.Batches.Components;

/// <summary>A batch's scripts. Moderators can also add one to the sample.</summary>
public partial class ReviewScriptTable
{
    private int _page = 1;

    [Parameter]
    [EditorRequired]
    public IReadOnlyList<ReviewScriptSummaryResponse> Items { get; set; } = [];

    [Parameter]
    public bool CanSample
    {
        get; set;
    }

    /// <summary>The user is the second marker, so they open scripts from second marking instead.</summary>
    [Parameter]
    public bool MarksHidden
    {
        get; set;
    }

    [Parameter]
    public bool Busy
    {
        get; set;
    }

    [Parameter]
    public EventCallback<Guid> AddToSample
    {
        get; set;
    }

    /// <summary>Online or offline links, from the batch view.</summary>
    [CascadingParameter]
    public ReviewLinks? Links
    {
        get; set;
    }

    [Inject]
    private IAcademicPresentation Presentation { get; set; } = default!;

    private ReviewLinks Routes => Links ?? ReviewLinks.Online;

    private IEnumerable<ReviewScriptSummaryResponse> PageItems => Items.Skip((_page - 1) * Presentation.PageSize).Take(Presentation.PageSize);

    protected override void OnParametersSet()
    {
        _page = Math.Clamp(_page, 1, Math.Max(1, (int)Math.Ceiling(Items.Count / (double)Presentation.PageSize)));
    }
}
