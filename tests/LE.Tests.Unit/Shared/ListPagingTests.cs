using System.Collections.ObjectModel;
using LE.SharedKernel.Dtos.Common;

namespace LE.Tests.Unit.Shared;

public sealed class ListPagingTests
{
    [Theory]
    [InlineData(1, 25, 0, 1, 25, 0)]
    [InlineData(2, 25, 26, 2, 25, 25)]
    [InlineData(2, 25, 25, 1, 25, 0)]
    [InlineData(0, 25, 80, 1, 25, 0)]
    [InlineData(int.MaxValue, 10, 95, 10, 10, 90)]
    [InlineData(1, 500, 95, 1, 100, 0)]
    [InlineData(1, 0, 3, 1, 1, 0)]
    public void ResolvesToAPageThatExists(int page, int pageSize, int total, int expectedPage, int expectedSize, int expectedSkip)
    {
        var position = ListPaging.Resolve(page, pageSize, total);

        Assert.Equal((expectedPage, expectedSize, expectedSkip), (position.Page, position.PageSize, position.Skip));
    }

    [Fact]
    public void AnEmptyGuidCursorMeansTheLastPage()
    {
        var last = new PagedResponse<int, Guid>(new Collection<int>([1]), 3, 1, 2, false, Guid.Empty);
        var middle = new PagedResponse<int, Guid>(new Collection<int>([1, 2]), 3, 1, 2, true, Guid.CreateVersion7());

        Assert.True(last.IsLastPage);
        Assert.True(middle.HasNextPage);
        Assert.Equal(2, middle.TotalPages);
    }
}
