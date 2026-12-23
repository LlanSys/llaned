namespace LE.SharedKernel.Dtos.Common;

/// <summary>A page that exists, with its size within the allowed range.</summary>
public readonly record struct ListPagePosition(int Page, int PageSize)
{
    public int Skip => (Page - 1) * PageSize;
}
