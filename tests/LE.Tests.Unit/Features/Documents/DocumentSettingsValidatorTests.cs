using LE.Infrastructure.Configuration;
using LE.Infrastructure.Features.Documents;
using Microsoft.Extensions.Options;

namespace LE.Tests.Unit.Features.Documents;

public sealed class DocumentSettingsValidatorTests
{
    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("  ")]
    [InlineData("OpenXml")]
    [InlineData("openxml")]
    public void BuiltInToolsNeedNoKey(string? provider)
    {
        Assert.True(Validate(new DocumentToolSettings { Excel = new() { Provider = provider } }, validKey: false).Succeeded);
    }

    [Fact]
    public void AnUnknownToolIsRefusedByName()
    {
        var result = Validate(new DocumentToolSettings { Excel = new() { Provider = "Clippy" } }, validKey: true);
        Assert.Equal("Documents:Excel:Provider must be empty, OpenXml or IronXL.", result.FailureMessage);
    }

    [Fact]
    public void AnIronToolNeedsAValidKey()
    {
        var settings = new DocumentToolSettings { Excel = new() { Provider = "IronXL" } };
        Assert.Contains("Documents:Iron:LicenseKey", Validate(settings, validKey: false).FailureMessage, StringComparison.Ordinal);
        Assert.True(Validate(settings, validKey: true).Succeeded);
    }

    [Fact]
    public void SmallIronToolsAreInEveryBuild()
    {
        Assert.True(Validate(new DocumentToolSettings { Excel = new() { Provider = "IronXL" }, Zip = new() { Provider = "IronZip" } }, validKey: true).Succeeded);
    }

    [Fact]
    public void LargeIronToolsNeedABuildThatHasThem()
    {
        var result = Validate(new DocumentToolSettings { Pdf = new() { Provider = "IronPdf" }, QrRead = new() { Provider = "IronQr" } }, validKey: true);
        Assert.Equal(DocumentProviders.HasIronTools, result.Succeeded);

        if (!DocumentProviders.HasIronTools)
        {
            Assert.Contains("Documents:Pdf:Provider is IronPdf, which is not in this build", result.FailureMessage, StringComparison.Ordinal);
            Assert.Contains("Documents:QrRead:Provider", result.FailureMessage, StringComparison.Ordinal);
        }
    }

    [Theory]
    [InlineData("suite", "ocr", "suite")]
    [InlineData("", "ocr", "ocr")]
    [InlineData(null, "ocr", "ocr")]
    public void TheIronOcrKeyIsUsedWhenThereIsNoOther(string? suite, string ocr, string expected)
    {
        var intake = Options.Create(new IntakeSettings { Extraction = new IntakeExtractionSettings { IronOcr = new IronOcrSettings { LicenseKey = ocr } } });
        Assert.Equal(expected, new IronLicense(intake).Key(new DocumentToolSettings { Iron = new() { LicenseKey = suite } }));
    }

    private static ValidateOptionsResult Validate(DocumentToolSettings settings, bool validKey)
    {
        return new DocumentSettingsValidator(new FixedLicense(validKey)).Validate(null, settings);
    }

    private sealed class FixedLicense(bool valid) : IronLicense(Options.Create(new IntakeSettings()))
    {
        public override bool IsValid(DocumentToolSettings settings)
        {
            return valid;
        }
    }
}
