using System.Text;
using LE.Infrastructure.Features.AcademicRegistry.RosterImport;
using LE.SharedKernel.Features.AcademicRegistry.Rosters;

namespace LE.Tests.Unit.Features.AcademicRegistry;

public sealed class CsvRosterParserTests
{
    private const string Header = RosterCsvFormat.Header;

    [Fact]
    public void QuotedFieldsKeepCommasEscapedQuotesAndLineBreaks()
    {
        var result = CsvRosterParser.Parse(Header + "\r\n\"REG/1\",\"Otieno, \"\"Brian\"\"\",b@example.edu,\r\n\"REG/2\",\"Line\r\nBreak\",,BSC\r\n");

        Assert.Null(result.Error);
        Assert.Equal(2, result.Rows.Count);
        Assert.Equal("Otieno, \"Brian\"", result.Rows[0].FullName);
        Assert.Equal("b@example.edu", result.Rows[0].Email);
        Assert.Null(result.Rows[0].ProgrammeCode);
        Assert.Equal("Line\r\nBreak", result.Rows[1].FullName);
        Assert.Equal(3, result.Rows[1].LineNumber);
    }

    [Fact]
    public async Task AByteOrderMarkAndAnyLineEndingAreAccepted()
    {
        var bytes = Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes(Header + "\rREG/1,Jane,,\nREG/2,John,,")).ToArray();
        using var stream = new MemoryStream(bytes);

        var result = await new CsvRosterParser().ParseAsync(stream, CancellationToken.None);

        Assert.Null(result.Error);
        Assert.Equal(["REG/1", "REG/2"], result.Rows.Select(row => row.RegistrationNumber).ToArray());
    }

    [Fact]
    public void HeaderIsRequiredButCaseAndSurroundingBlankLinesAreTolerated()
    {
        Assert.NotNull(CsvRosterParser.Parse("Name,Number\nA,B\n").Error);
        Assert.NotNull(CsvRosterParser.Parse("REG/1,Jane,,\n").Error);
        Assert.NotNull(CsvRosterParser.Parse("RegistrationNumber,FullName,Email\nREG/1,Jane,x\n").Error);
        var result = CsvRosterParser.Parse("\n registrationnumber , fullname,EMAIL,programmecode\n\nREG/1,Jane,,\n\n");
        Assert.Null(result.Error);
        Assert.Single(result.Rows);
    }

    [Fact]
    public void DuplicateRegistrationNumbersAreFlaggedAfterNormalisation()
    {
        var result = CsvRosterParser.Parse(Header + "\nreg/1,Jane,,\n  REG/1 ,Jane Again,,\nREG/2,John,,\n");

        Assert.Null(result.Rows[0].Error);
        Assert.Equal("Registration number repeats line 2.", result.Rows[1].Error);
        Assert.Null(result.Rows[2].Error);
    }

    [Fact]
    public void RowsWithTheWrongShapeAreFlaggedNotDropped()
    {
        var result = CsvRosterParser.Parse(Header + "\nREG/1,Jane\nREG/2,John,,,extra\n");

        Assert.All(result.Rows, row => Assert.StartsWith("Expected 4 columns", row.Error, StringComparison.Ordinal));
        Assert.Equal("REG/1", result.Rows[0].RegistrationNumber);
    }

    [Fact]
    public void MalformedQuotingRefusesTheFile()
    {
        Assert.Contains("not closed", CsvRosterParser.Parse(Header + "\n\"REG/1,Jane,,\n").Error, StringComparison.Ordinal);
        Assert.Contains("quote inside", CsvRosterParser.Parse(Header + "\nRE\"G,Jane,,\n").Error, StringComparison.Ordinal);
        Assert.Contains("after a closing quote", CsvRosterParser.Parse(Header + "\n\"REG\"x,Jane,,\n").Error, StringComparison.Ordinal);
    }

    [Fact]
    public void EmptyAndOversizedFilesAreRefused()
    {
        Assert.Equal("The file has no student rows.", CsvRosterParser.Parse(Header + "\n\n").Error);
        var rows = string.Concat(Enumerable.Range(1, RosterCsvFormat.MaxRows + 1).Select(index => $"R{index},Name,,\n"));
        Assert.Contains("more than", CsvRosterParser.Parse(Header + "\n" + rows).Error, StringComparison.Ordinal);
        Assert.Null(CsvRosterParser.Parse(Header + "\n" + string.Concat(Enumerable.Range(1, RosterCsvFormat.MaxRows)
            .Select(index => $"R{index},Name,,\n"))).Error);
    }

    [Fact]
    public async Task FilesOverTwoMegabytesOrNotUtf8AreRefused()
    {
        using var large = new MemoryStream(new byte[RosterCsvFormat.MaxBytes + 1]);
        Assert.Equal("The file is larger than 2 MB.", (await new CsvRosterParser().ParseAsync(large, CancellationToken.None)).Error);

        using var latin1 = new MemoryStream([.. Encoding.ASCII.GetBytes(Header + "\nREG/1,Ren"), 0xE9, (byte)',', (byte)',']);
        Assert.Contains("UTF-8", (await new CsvRosterParser().ParseAsync(latin1, CancellationToken.None)).Error, StringComparison.Ordinal);
    }
}
