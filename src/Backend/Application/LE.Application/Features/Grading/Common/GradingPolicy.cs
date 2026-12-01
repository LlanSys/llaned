namespace LE.Application.Features.Grading.Common;

/// <summary>
/// Review and scoring rules from configuration: answers below ReviewThreshold confidence are flagged, answers with a
/// diagram are flagged when ReviewDiagrams is set, and typed objective scripts skip the model when allowed.
/// </summary>
public sealed record GradingPolicy(decimal ReviewThreshold, bool ReviewDiagrams, bool SkipModelForTypedObjective)
{
    public static GradingPolicy Default { get; } = new(0.7m, true, true);
}
