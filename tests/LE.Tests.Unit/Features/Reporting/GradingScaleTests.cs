using LE.Domain.Features.Reporting.Common;
using LE.Domain.Features.Reporting.Results;
using LE.Domain.Features.Reporting.Settings.Entities;
using LE.Domain.Features.Reporting.Settings.Enums;

namespace LE.Tests.Unit.Features.Reporting;

public sealed class GradingScaleTests
{
    [Fact]
    public void EveryStartingScaleIsValid()
    {
        Assert.All(GradingScale.Levels, level => GradingScale.Validate(GradingScale.StartingFor(level)));
    }

    [Fact]
    public void AScaleIsTidiedAndKeptInOrder()
    {
        var item = GradeScale.Create(GradeScaleScope.Programme, "nursing", new GradingScale(50, [new(" Fail ", 0), new("Pass", 50)]));
        Assert.Equal([new GradeBand("Pass", 50), new GradeBand("Fail", 0)], item.Scale.Bands);
        Assert.Equal(50, item.Scale.PassMark);
    }

    public static TheoryData<int, GradeBand[]> InvalidScales => new()
    {
        { 50, [new("Pass", 50)] },
        { 50, [new("Pass", 50), new("Fail", 10)] },
        { 50, [new("Pass", 50), new("pass", 0)] },
        { 50, [new("Pass", 50), new("Credit", 50), new("Fail", 0)] },
        { 50, [new("Pass", 101), new("Good", 50), new("Fail", 0)] },
        { 50, [new("Pass", 50), new(" ", 0)] },
        { 45, [new("Pass", 50), new("Fail", 0)] },
        { 0, [new("Pass", 50), new("Fail", 0)] }
    };

    [Theory]
    [MemberData(nameof(InvalidScales))]
    public void AnInvalidScaleIsRefused(int passMark, GradeBand[] bands)
    {
        Assert.Throws<ReportingRuleException>(() => GradingScale.Validate(new GradingScale(passMark, bands)));
    }

    [Fact]
    public void WeightsStayBetweenZeroAndAHundredAndNameWhatTheyApplyTo()
    {
        Assert.Throws<ReportingRuleException>(() => WeightingRule.Create(WeightingScope.Workspace, Guid.Empty, 101));
        Assert.Throws<ReportingRuleException>(() => WeightingRule.Create(WeightingScope.Workspace, Guid.Empty, -1));
        Assert.Throws<ReportingRuleException>(() => WeightingRule.Create(WeightingScope.Course, Guid.Empty, 30));
        Assert.Throws<ReportingRuleException>(() => WeightingRule.Create(WeightingScope.Workspace, Guid.CreateVersion7(), 30));
    }
}
