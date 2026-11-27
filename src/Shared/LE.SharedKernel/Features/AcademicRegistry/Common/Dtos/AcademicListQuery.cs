namespace LE.SharedKernel.Features.AcademicRegistry.Common.Dtos;

/// <summary>Paging and search shared by registry list endpoints.</summary>
public sealed class AcademicListQuery
{
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 25;
    public string? Search { get; set; }
    public Guid? ParentId { get; set; }
    public string? Status { get; set; }

    public string ToQueryString()
    {
        var parts = new List<string>
        {
            "page=" + Page.ToString(System.Globalization.CultureInfo.InvariantCulture),
            "pageSize=" + PageSize.ToString(System.Globalization.CultureInfo.InvariantCulture)
        };

        if (!string.IsNullOrWhiteSpace(Search))
        {
            parts.Add("search=" + Uri.EscapeDataString(Search.Trim()));
        }

        if (ParentId is { } parent)
        {
            parts.Add("parentId=" + parent.ToString("D"));
        }

        if (!string.IsNullOrWhiteSpace(Status))
        {
            parts.Add("status=" + Uri.EscapeDataString(Status));
        }

        return "?" + string.Join('&', parts);
    }
}
