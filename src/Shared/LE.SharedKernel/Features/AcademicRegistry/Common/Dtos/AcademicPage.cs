namespace LE.SharedKernel.Features.AcademicRegistry.Common.Dtos;

public sealed record AcademicPage<T>(IReadOnlyList<T> Items, int TotalRecords, int Page, int PageSize)
{
    public int TotalPages => PageSize <= 0 ? 0 : (int)Math.Ceiling(TotalRecords / (double)PageSize);
}
