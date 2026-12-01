using System.Globalization;
using LE.Application.Features.Grading.Common;

namespace LE.Application.Features.Grading.Scoring;

/// <summary>
/// An answer needs review when it was unreadable or missing, its confidence is below the threshold, or it contains
/// a diagram while diagrams are reviewed. Returns the reasons, or null when none applies.
/// </summary>
public static class ReviewRules
{
    public static string? Evaluate(GradingPolicy policy, ModelAnswerReading reading)
    {
        ArgumentNullException.ThrowIfNull(policy);
        ArgumentNullException.ThrowIfNull(reading);
        var reasons = new List<string>();

        if (reading.Unreadable)
        {
            reasons.Add("The answer is unreadable or missing.");
        }

        if (reading.Confidence < policy.ReviewThreshold)
        {
            reasons.Add(string.Create(CultureInfo.InvariantCulture, $"Read with {reading.Confidence * 100m:0}% confidence."));
        }

        if (reading.HasDiagram && policy.ReviewDiagrams)
        {
            reasons.Add("The answer contains a diagram.");
        }

        return reasons.Count == 0 ? null : string.Join(" ", reasons);
    }
}
