using System.Globalization;
using System.Text.Json;
using LE.Application.Features.Grading.Contracts;
using LE.Application.Features.Grading.Scoring;
using LE.Infrastructure.Configuration;
using Microsoft.Extensions.Options;

namespace LE.Infrastructure.Features.Grading.Models;

/// <summary>
/// Deterministic grading for tests, CI and the local stack; no vendor is called. Objective targets read as the scheme
/// expects and essay criteria score their maximum. An exam title containing [fake-refuse] is refused; a stem
/// containing [fake-low] reads with low confidence, one containing [fake-diagram] reports a diagram, and one containing
/// [fake-omit] is left out of the reply unless its target is asked for alone.
/// </summary>
internal sealed class FakeGradingModel(IOptions<GradingSettings> options) : IGradingModel
{
    public const string RefuseMarker = "[fake-refuse]";
    public const string LowConfidenceMarker = "[fake-low]";
    public const string DiagramMarker = "[fake-diagram]";
    public const string OmitMarker = "[fake-omit]";

    public string Provider => nameof(GradingProvider.Fake);

    public string Model => "fake-grader";

    public Task<GradingModelResult> GradeAsync(GradingModelRequest request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        var input = 500L + (1_000L * request.Pages.Count);
        var requestId = "fake-" + Guid.CreateVersion7().ToString("N");

        if (request.Prompt.Instructions.Contains(RefuseMarker, StringComparison.OrdinalIgnoreCase))
        {
            return Task.FromResult(new GradingModelResult(GradingModelOutcome.Refused, null, requestId, input, 10, "fake"));
        }

        var answers = request.Targets
            .Where(target => request.Targets.Count == 1 || !target.Stem.Contains(OmitMarker, StringComparison.OrdinalIgnoreCase))
            .Select(target => Read(target, options.Value.Fake.Confidence))
            .ToList();

        var json = JsonSerializer.Serialize(new
        {
            answers
        });

        return Task.FromResult(new GradingModelResult(GradingModelOutcome.Completed, json, requestId, input, 300, null));
    }

    private static Dictionary<string, object> Read(GradingTarget target, decimal confidence)
    {
        var answer = target.Answer;
        var correct = answer?.CorrectOptions ?? [];
        var transcription = target.Kind switch
        {
            GradingTargetKind.ShortText => answer is { AcceptedAnswers.Count: > 0 } ? answer.AcceptedAnswers[0] : string.Empty,
            GradingTargetKind.Numeric => answer?.NumericValue?.ToString(CultureInfo.InvariantCulture) ?? string.Empty,
            GradingTargetKind.Essay => answer?.ModelAnswer ?? "An answer.",
            _ => string.Join(", ", correct)
        };

        var criteria = target.UsesRubric
            ? target.Criteria.Select((criterion, index) => (object)new Dictionary<string, object>
            {
                ["criterion"] = index + 1,
                ["score"] = criterion.MaxMarks,
                ["reason"] = "Meets the criterion."
            }).ToList()
            : [];

        return new Dictionary<string, object>
        {
            ["label"] = target.Label,
            ["transcription"] = transcription,
            ["chosen_options"] = target.Kind is GradingTargetKind.Mcq or GradingTargetKind.MultiSelect or GradingTargetKind.TrueFalse ? correct : [],
            ["has_diagram"] = target.Stem.Contains(DiagramMarker, StringComparison.OrdinalIgnoreCase),
            ["page_refs"] = new[] { 1 },
            ["unreadable"] = false,
            ["confidence"] = target.Stem.Contains(LowConfidenceMarker, StringComparison.OrdinalIgnoreCase) ? 0.4m : confidence,
            ["criteria"] = criteria
        };
    }
}
