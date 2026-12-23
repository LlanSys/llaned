using System.Text.RegularExpressions;

namespace LE.Tests.Architecture;

/// <summary>Every listing uses a shared pager, so page size follows the workspace setting and record counts always show.</summary>
public sealed class ListingPagerTests
{
    private const string SharedPager = "AcademicPager.razor";

    [Fact]
    public void ListingsUseTheSharedPagers()
    {
        var root = FindRepositoryRoot();
        var pages = Directory.EnumerateFiles(Path.Combine(root, "src", "Frontend"), "*.razor", SearchOption.AllDirectories).ToArray();

        var offenders = pages
            .Where(path => !string.Equals(Path.GetFileName(path), SharedPager, StringComparison.Ordinal))
            .Where(path => File.ReadAllText(path) is var text
                && (text.Contains("<MudTablePager", StringComparison.Ordinal) || text.Contains("<MudPagination", StringComparison.Ordinal)))
            .Select(path => Path.GetRelativePath(root, path))
            .ToArray();

        Assert.NotEmpty(pages);
        Assert.True(offenders.Length == 0, "Use GlobalTablePager or AcademicPager in: " + string.Join(", ", offenders));
    }

    /// <summary>MudTable shows only 10 rows of a page when it has a pager and no RowsPerPage, which hides the rest of a server page.</summary>
    [Fact]
    public void TablesWithAPagerSetTheirRowsPerPage()
    {
        var root = FindRepositoryRoot();

        var tables = Directory.EnumerateFiles(Path.Combine(root, "src", "Frontend"), "*.razor", SearchOption.AllDirectories)
            .SelectMany(path => Regex.Matches(File.ReadAllText(path), @"<MudTable\b.*?</MudTable>", RegexOptions.Singleline)
                .Select(match => (Path: Path.GetRelativePath(root, path), Markup: match.Value)))
            .Where(table => table.Markup.Contains("<PagerContent>", StringComparison.Ordinal))
            .ToArray();

        var offenders = tables.Where(table => !table.Markup.Contains("RowsPerPage=", StringComparison.Ordinal)).Select(table => table.Path).ToArray();

        Assert.NotEmpty(tables);
        Assert.True(offenders.Length == 0, "Set RowsPerPage on the paged tables in: " + string.Join(", ", offenders));
    }

    private static string FindRepositoryRoot()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);

        while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "AGENTS.md")))
        {
            directory = directory.Parent;
        }

        return directory?.FullName ?? throw new InvalidOperationException("Repository root was not found.");
    }
}
