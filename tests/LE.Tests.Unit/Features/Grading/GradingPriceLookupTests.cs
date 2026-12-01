using LE.Infrastructure.Configuration;
using LE.Infrastructure.Features.Grading;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Options;

namespace LE.Tests.Unit.Features.Grading;

/// <summary>
/// Bedrock model IDs contain ':' (a configuration section separator), so their prices cannot be keyed by the raw ID.
/// A lookup that silently fell back to the default price overstated Nova's cost about 13 times.
/// </summary>
public sealed class GradingPriceLookupTests
{
    [Theory]
    [InlineData("us.amazon.nova-2-lite-v1:0")]
    [InlineData("global.amazon.nova-2-lite-v1:0")]
    [InlineData("amazon.nova-2-lite-v1:0")]
    public void NovaIsPricedFromItsColonFreeKeyWhateverTheRouting(string model)
    {
        var price = Configuration().PriceFor(model);

        Assert.Equal(0.33m, price.InputPerMillion);
        Assert.Equal(2.75m, price.OutputPerMillion);
    }

    [Fact]
    public void ExactKeysStillWinAndUnknownModelsUseTheDefault()
    {
        var configuration = Configuration();

        Assert.Equal(4m, configuration.PriceFor("anthropic.claude-opus-5-5").InputPerMillion);
        Assert.Equal(5m, configuration.PriceFor("some-new-model").InputPerMillion);
    }

    /// <summary>Binds from real configuration, the same way appsettings.json is bound.</summary>
    private static GradingConfiguration Configuration()
    {
        var root = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["Grading:PricePerMTok:amazon.nova-2-lite-v1:InputPerMillion"] = "0.33",
            ["Grading:PricePerMTok:amazon.nova-2-lite-v1:OutputPerMillion"] = "2.75",
            ["Grading:PricePerMTok:anthropic.claude-opus-5-5:InputPerMillion"] = "4",
            ["Grading:PricePerMTok:anthropic.claude-opus-5-5:OutputPerMillion"] = "20"
        }).Build();

        var settings = root.GetSection("Grading").Get<GradingSettings>() ?? new GradingSettings();
        return new GradingConfiguration(Options.Create(settings));
    }
}
