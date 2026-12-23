namespace LE.SharedKernel.Dtos.Common;

/// <summary>
/// The numbered-page rules shared by list endpoints. Page sizes go up to the largest the workspace page-size setting
/// offers, and a page past the end becomes the last page, so removing the last row of a page never leaves it empty.
/// </summary>
public static class ListPaging
{
    public const int DefaultPageSize = 25;
    public const int MaxPageSize = 100;

    public static ListPagePosition Resolve(int page, int pageSize, int totalRecords)
    {
        var size = Math.Clamp(pageSize, 1, MaxPageSize);
        var last = Math.Max(1, (int)Math.Ceiling(totalRecords / (double)size));
        return new ListPagePosition(Math.Clamp(page, 1, last), size);
    }
}
