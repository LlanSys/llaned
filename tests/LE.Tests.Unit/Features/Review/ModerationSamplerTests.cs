using LE.Domain.Features.Review.Batches.Services;
using static LE.Tests.Unit.Features.Review.ReviewTestData;

namespace LE.Tests.Unit.Features.Review;

public sealed class ModerationSamplerTests
{
    [Theory]
    [InlineData(0, 0)]
    [InlineData(3, 3)]
    [InlineData(5, 5)]
    [InlineData(50, 5)]
    [InlineData(51, 6)]
    [InlineData(200, 20)]
    public void SizeIsTenPercentWithAtLeastFive(int scripts, int expected)
    {
        Assert.Equal(expected, ModerationSampler.SizeFor(scripts));
    }

    [Theory]
    [InlineData(39.99, 0)]
    [InlineData(40, 1)]
    [InlineData(59.99, 1)]
    [InlineData(60, 2)]
    [InlineData(79.99, 2)]
    [InlineData(80, 3)]
    [InlineData(100, 3)]
    public void ThePassingRangeSplitsInThree(double percent, int band)
    {
        Assert.Equal(band, ModerationSampler.BandOf((decimal)percent, 40m));
    }

    [Theory]
    [InlineData(3)]
    [InlineData(5)]
    [InlineData(50)]
    [InlineData(200)]
    public void EveryBandIsSeenWhenTheSampleIsBigEnough(int count)
    {
        var batch = Batch();
        decimal[] marks = [20m, 45m, 65m, 90m];
        var scripts = Enumerable.Range(0, count).Select(index => Approved(batch, marks[index % marks.Length])).ToList();

        var sample = ModerationSampler.Draw(scripts, [], 40m, _ => 0);

        Assert.Equal(ModerationSampler.SizeFor(count), sample.Count);
        Assert.Equal(sample.Count, sample.Distinct().Count());
        var bands = scripts.Where(script => sample.Contains(script.Id)).Select(script => ModerationSampler.BandOf(script.Percent, 40m)).Distinct();
        Assert.Equal(Math.Min(4, count), bands.Count());
    }

    [Theory]
    [InlineData(10)]
    [InlineData(95)]
    public void ABatchInOneBandStillFillsTheSample(int mark)
    {
        var batch = Batch();
        var scripts = Enumerable.Range(0, 200).Select(_ => Approved(batch, mark)).ToList();

        var sample = ModerationSampler.Draw(scripts, [], 40m, size => size - 1);

        Assert.Equal(20, sample.Distinct().Count());
    }

    [Fact]
    public void RequiredScriptsAreAlwaysDrawn()
    {
        var batch = Batch();
        var scripts = Enumerable.Range(0, 50).Select(_ => Approved(batch, 50m)).ToList();

        var sample = ModerationSampler.Draw(scripts, [scripts[^1].Id], 40m, _ => 0);

        Assert.Contains(scripts[^1].Id, sample);
        Assert.Equal(5, sample.Count);
    }
}
