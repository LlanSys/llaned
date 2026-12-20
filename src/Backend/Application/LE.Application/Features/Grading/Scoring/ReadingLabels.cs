namespace LE.Application.Features.Grading.Scoring;

/// <summary>
/// Matches the model's readings to targets by label. The exact label is taken first. A model may instead copy the
/// prompt's heading ("[2] type Essay, 8 mark(s)"), so a target still without a reading takes one whose text starts
/// with exactly that label in square brackets. Each reading serves at most one target.
/// </summary>
public static class ReadingLabels
{
    /// <summary>The reading for each target, in target order; null where the model returned none.</summary>
    public static IReadOnlyList<ModelAnswerReading?> Match(IReadOnlyList<GradingTarget> targets, IReadOnlyList<ModelAnswerReading> readings)
    {
        ArgumentNullException.ThrowIfNull(targets);
        ArgumentNullException.ThrowIfNull(readings);
        var matched = new ModelAnswerReading?[targets.Count];
        var used = new bool[readings.Count];
        Assign(targets, readings, matched, used, IsExact);
        Assign(targets, readings, matched, used, StartsWithBracketed);
        return matched;
    }

    private static void Assign(
        IReadOnlyList<GradingTarget> targets,
        IReadOnlyList<ModelAnswerReading> readings,
        ModelAnswerReading?[] matched,
        bool[] used,
        Func<string, string, bool> isMatch)
    {
        for (var target = 0; target < targets.Count; target++)
        {
            for (var reading = 0; reading < readings.Count && matched[target] is null; reading++)
            {
                if (!used[reading] && isMatch(readings[reading].Label, targets[target].Label))
                {
                    matched[target] = readings[reading];
                    used[reading] = true;
                }
            }
        }
    }

    private static bool IsExact(string returned, string label)
    {
        return string.Equals(Compact(returned), Compact(label), StringComparison.OrdinalIgnoreCase);
    }

    private static bool StartsWithBracketed(string returned, string label)
    {
        var text = returned.TrimStart();
        var close = text.IndexOf(']', StringComparison.Ordinal);

        if (!text.StartsWith('[') || close < 0 || !IsExact(text[1..close], label))
        {
            return false;
        }

        var rest = text[(close + 1)..];

        if (rest.Length == 0)
        {
            return true;
        }

        // "[1](a)", "[1]0" and "[1].2" name another target, so text that continues the label is not a match.
        var next = rest.TrimStart();
        return !char.IsLetterOrDigit(rest[0]) && rest[0] != '.' && !next.StartsWith('(') && !next.StartsWith('[');
    }

    private static string Compact(string label)
    {
        return string.Concat(label.Where(character => !char.IsWhiteSpace(character)));
    }
}
