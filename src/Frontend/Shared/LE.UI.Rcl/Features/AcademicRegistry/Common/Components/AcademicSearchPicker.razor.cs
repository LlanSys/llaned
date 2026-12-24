using LE.SharedKernel.Dtos.Common;
using LE.SharedKernel.Features.AcademicRegistry.Common.Dtos;
using LE.UI.Rcl.Features.AcademicRegistry.Common.Services;
using Microsoft.AspNetCore.Components;

namespace LE.UI.Rcl.Features.AcademicRegistry.Common.Components;

/// <summary>
/// Picks one item from a list too long to load whole. The API searches it and returns the first page, and the picker says
/// how many more match, so nothing is left out silently.
/// </summary>
public partial class AcademicSearchPicker<TItem>
    where TItem : class
{
    private string? _error;
    private int _shown;
    private int _total;

    [Parameter]
    public string Label { get; set; } = string.Empty;

    [Parameter]
    public string? Placeholder
    {
        get; set;
    }

    [Parameter]
    public TItem? Value
    {
        get; set;
    }

    [Parameter]
    public EventCallback<TItem?> ValueChanged
    {
        get; set;
    }

    /// <summary>Reads one page of matches: search text, page and page size.</summary>
    [Parameter]
    [EditorRequired]
    public Func<string?, int, int, CancellationToken, Task<AppResponse<AcademicPage<TItem>>>> Search { get; set; } = default!;

    [Parameter]
    [EditorRequired]
    public Func<TItem, string> ItemText { get; set; } = default!;

    /// <summary>An optional second line for an item in the list.</summary>
    [Parameter]
    public Func<TItem, string?>? ItemDetail
    {
        get; set;
    }

    [Inject]
    private IAcademicPresentation Presentation { get; set; } = default!;

    private async Task<IEnumerable<TItem>> FindAsync(string? text, CancellationToken cancellationToken)
    {
        var response = await Search(text, 1, Presentation.PageSize, cancellationToken);

        // A slower answer to older text must not replace the counts of a newer one.
        cancellationToken.ThrowIfCancellationRequested();
        var items = response.Data?.Items ?? [];
        _error = response.IsSuccess ? null : response.Message ?? "The list could not be loaded.";
        _shown = items.Count;
        _total = response.Data?.TotalRecords ?? 0;
        return items;
    }
}
