using LE.Application.Utilities;

namespace LE.Tests.Unit.Application;

public sealed class LabelSearchTests
{
    private static readonly string?[] Labels = ["CAT 1", "CSC 301", "Algorithms", "2026/27 Semester 1", "Group A", null];

    [Theory]
    [InlineData(null)]
    [InlineData("   ")]
    [InlineData("algo")]
    [InlineData("a")]
    [InlineData("cat 1")]
    [InlineData("csc cat")]
    [InlineData("GROUP a algorithms")]
    [InlineData("CSC 301 · CAT 1 · 2026/27 Semester 1 · Group A")]
    public void EveryTypedWordMatchesSomeLabel(string? search)
    {
        Assert.True(LabelSearch.Matches(LabelSearch.Words(search), Labels));
    }

    [Theory]
    [InlineData("physics")]
    [InlineData("algorithms physics")]
    [InlineData("group g")]
    [InlineData("cat 3")]
    public void AWordNoLabelHasExcludesTheItem(string search)
    {
        Assert.False(LabelSearch.Matches(LabelSearch.Words(search), Labels));
    }
}
