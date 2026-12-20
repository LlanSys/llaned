using System.Text.Json;
using LE.Application.Features.Grading.Scoring;

namespace LE.Tests.Unit.Features.Grading;

public sealed class GradingResponseAndPromptTests
{
    [Fact]
    public void ValidOutputParsesWithEveryField()
    {
        var parsed = GradingResponseParser.Parse(GradingTestData.PerfectJson(0.8m, diagram: true));

        Assert.True(parsed.IsValid);
        Assert.Equal(6, parsed.Answers!.Count);
        var essay = parsed.Answers[5];
        Assert.Equal("6", essay.Label);
        Assert.True(essay.HasDiagram);
        Assert.Equal(0.8m, essay.Confidence);
        Assert.Equal([1], essay.PageRefs);
        Assert.Equal([1, 2, 3], essay.Criteria.Select(item => item.Criterion));
    }

    [Theory]
    [InlineData(null, "no output")]
    [InlineData("not json", "not valid JSON")]
    [InlineData("{\"results\":[]}", "no answers list")]
    [InlineData("{\"answers\":[{\"transcription\":\"x\"}]}", "no label")]
    [InlineData("{\"answers\":[{\"label\":\"1\",\"criteria\":[{\"criterion\":1}]}]}", "does not match")]
    public void InvalidOutputIsRejectedWithAReason(string? json, string reason)
    {
        var parsed = GradingResponseParser.Parse(json);
        Assert.False(parsed.IsValid);
        Assert.Contains(reason, parsed.Error, StringComparison.Ordinal);
    }

    [Fact]
    public void FencedOutputAndOutOfRangeConfidenceAreTolerated()
    {
        var parsed = GradingResponseParser.Parse("```json\n{\"answers\":[{\"label\":\"1\",\"confidence\":7,\"page_refs\":[2,0,2]}]}\n```");

        var answer = Assert.Single(parsed.Answers!);
        Assert.Equal(1m, answer.Confidence);
        Assert.Equal([2], answer.PageRefs);
        Assert.Empty(answer.ChosenOptions);
    }

    /// <summary>
    /// Snapshot of the prompt template and schema. A change here re-versions every grade's audit, so update the
    /// expected version deliberately together with the evaluation results.
    /// </summary>
    [Fact]
    public void PromptVersionAndSchemaAreStable()
    {
        Assert.Equal("g1-", GradingPrompt.Version[..3]);
        Assert.Equal(15, GradingPrompt.Version.Length);
        Assert.Equal(ExpectedVersion, GradingPrompt.Version);

        using var schema = JsonDocument.Parse(GradingPrompt.Schema);
        var item = schema.RootElement.GetProperty("properties").GetProperty("answers").GetProperty("items");
        Assert.False(item.GetProperty("additionalProperties").GetBoolean());
        Assert.Equal(
            ["label", "transcription", "chosen_options", "has_diagram", "page_refs", "unreadable", "confidence", "criteria"],
            item.GetProperty("required").EnumerateArray().Select(entry => entry.GetString()));
    }

    [Fact]
    public void PromptsCarryRubricsButNeverObjectiveAnswers()
    {
        var scheme = GradingTestData.Scheme("Data Structures CAT");
        var prompt = GradingPrompt.Build(scheme, GradingTargets.Build(scheme), 2);

        Assert.Equal(GradingPrompt.SystemText, prompt.System);
        Assert.Contains("Exam: Data Structures CAT. The script has 2 page(s)", prompt.Instructions, StringComparison.Ordinal);
        Assert.Contains("[1]\nType: Mcq, 2 mark(s)", prompt.Instructions, StringComparison.Ordinal);
        Assert.Contains("Options: A, B, C", prompt.Instructions, StringComparison.Ordinal);
        Assert.Contains("Unit: m", prompt.Instructions, StringComparison.Ordinal);
        Assert.Contains("Model answer: Stacks are LIFO; queues are FIFO.", prompt.Instructions, StringComparison.Ordinal);
        Assert.Contains("3. Compares them (maximum 2) Levels: 0: none; 1: partial; 2: clear", prompt.Instructions, StringComparison.Ordinal);
        Assert.DoesNotContain("Last in, first out", prompt.Instructions, StringComparison.Ordinal);
        Assert.DoesNotContain("12.5", prompt.Instructions, StringComparison.Ordinal);
        Assert.DoesNotContain(GradingPrompt.FollowUp, prompt.Instructions, StringComparison.Ordinal);
        Assert.Equal(GradingPrompt.Version, prompt.Version);
    }

    private const string ExpectedVersion = "g1-05ec7bb66cb4";
}
