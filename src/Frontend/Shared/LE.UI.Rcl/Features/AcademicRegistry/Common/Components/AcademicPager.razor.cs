using Microsoft.AspNetCore.Components;

namespace LE.UI.Rcl.Features.AcademicRegistry.Common.Components;

public partial class AcademicPager
{
    [Parameter]
    public int Page { get; set; } = 1;

    [Parameter]
    [EditorRequired]
    public int PageSize { get; set; }

    [Parameter]
    public int TotalRecords { get; set; }

    [Parameter]
    public EventCallback<int> PageChanged { get; set; }

    private int TotalPages => PageSize <= 0 ? 0 : (int)Math.Ceiling(TotalRecords / (double)PageSize);

    private string Summary => TotalRecords == 1 ? "1 record" : $"{TotalRecords} records";

    private Task OnPageChanged(int page)
    {
        return PageChanged.InvokeAsync(page);
    }
}
