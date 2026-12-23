using LE.UI.Rcl.Features.AcademicRegistry.Common.Services;
using Microsoft.AspNetCore.Components;

namespace LE.UI.Rcl.Features.AcademicRegistry.Common.Components;

/// <summary>Pages a list that is already loaded in full, such as the rows of an open batch, with the shared pager below it.</summary>
public partial class AcademicPagedList<TItem>
{
    private int _page = 1;

    [Parameter]
    [EditorRequired]
    public IReadOnlyList<TItem> Items { get; set; } = [];

    /// <summary>The table, given the current page's rows.</summary>
    [Parameter]
    [EditorRequired]
    public RenderFragment<IReadOnlyList<TItem>> ChildContent { get; set; } = default!;

    [Inject]
    private IAcademicPresentation Presentation { get; set; } = default!;

    private IReadOnlyList<TItem> PageItems => Items.Skip((_page - 1) * Presentation.PageSize).Take(Presentation.PageSize).ToList();

    protected override void OnParametersSet()
    {
        _page = Math.Clamp(_page, 1, Math.Max(1, (int)Math.Ceiling(Items.Count / (double)Presentation.PageSize)));
    }
}
