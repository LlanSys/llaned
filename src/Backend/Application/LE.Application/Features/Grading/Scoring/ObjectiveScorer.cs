using System.Globalization;
using System.Text.RegularExpressions;

namespace LE.Application.Features.Grading.Scoring;

/// <summary>
/// Scores objective targets in code against the scheme, so the arithmetic is deterministic and auditable: exact
/// options for single-answer and true/false, all-or-nothing or partial credit for multi-select, accepted texts with
/// the scheme's case rule for short answers, and a tolerance for numeric answers.
/// </summary>
public static partial class ObjectiveScorer
{
    public static decimal Score(GradingTarget target, IReadOnlyList<string> chosenOptions, string? text)
    {
        ArgumentNullException.ThrowIfNull(target);
        ArgumentNullException.ThrowIfNull(chosenOptions);
        var answer = target.Answer;

        if (answer is null || target.MaxMarks <= 0)
        {
            return 0m;
        }

        var fraction = target.Kind switch
        {
            GradingTargetKind.Mcq => Single(answer.CorrectOptions, Options(chosenOptions, text, target.OptionLabels)),
            GradingTargetKind.MultiSelect => Multiple(answer.CorrectOptions, Options(chosenOptions, text, target.OptionLabels), answer.AllowPartialCredit),
            GradingTargetKind.TrueFalse => TrueFalse(answer.CorrectOptions, chosenOptions, text),
            GradingTargetKind.ShortText => ShortText(answer.AcceptedAnswers, text, answer.CaseSensitive),
            GradingTargetKind.Numeric => Numeric(answer.NumericValue, answer.Tolerance, text),
            _ => 0m
        };

        return Math.Round(target.MaxMarks * fraction, 2, MidpointRounding.AwayFromZero);
    }

    /// <summary>Option labels chosen, from the model's list or, when empty, from the text (for example "B" or "A, C").</summary>
    public static IReadOnlyList<string> Options(IReadOnlyList<string> chosenOptions, string? text, IReadOnlyList<string> optionLabels)
    {
        ArgumentNullException.ThrowIfNull(chosenOptions);
        ArgumentNullException.ThrowIfNull(optionLabels);
        var labels = optionLabels.Select(label => label.Trim().ToUpperInvariant()).ToHashSet(StringComparer.Ordinal);
        var source = chosenOptions.Count > 0 ? chosenOptions : Tokens().Split(text ?? string.Empty);

        return source.Select(option => option.Trim().TrimEnd('.', ')').TrimStart('(').ToUpperInvariant())
            .Where(option => option.Length > 0 && (labels.Count == 0 || labels.Contains(option)))
            .Distinct(StringComparer.Ordinal)
            .ToList();
    }

    private static decimal Single(IReadOnlyList<string> correct, IReadOnlyList<string> chosen)
    {
        return chosen.Count == 1 && correct.Count == 1 && string.Equals(chosen[0], correct[0].Trim().ToUpperInvariant(), StringComparison.Ordinal) ? 1m : 0m;
    }

    private static decimal Multiple(IReadOnlyList<string> correct, IReadOnlyList<string> chosen, bool partial)
    {
        var expected = correct.Select(option => option.Trim().ToUpperInvariant()).ToHashSet(StringComparer.Ordinal);

        if (expected.Count == 0 || chosen.Count == 0)
        {
            return 0m;
        }

        if (!partial)
        {
            return expected.SetEquals(chosen) ? 1m : 0m;
        }

        // Each correct option earns its share; each wrong option takes one share back, never below zero.
        var right = chosen.Count(expected.Contains);
        var wrong = chosen.Count - right;
        return Math.Clamp((decimal)(right - wrong) / expected.Count, 0m, 1m);
    }

    private static decimal TrueFalse(IReadOnlyList<string> correct, IReadOnlyList<string> chosen, string? text)
    {
        var expected = correct.Count == 0 ? null : correct[0].Trim();
        var given = Boolean(chosen.Count == 1 ? chosen[0] : chosen.Count == 0 ? text : null);
        return expected is not null && given is not null && string.Equals(expected, given, StringComparison.OrdinalIgnoreCase) ? 1m : 0m;
    }

    private static string? Boolean(string? value)
    {
        var text = value?.Trim().TrimEnd('.').ToUpperInvariant();
        return text switch
        {
            "TRUE" or "T" => "True",
            "FALSE" or "F" => "False",
            _ => null
        };
    }

    private static decimal ShortText(IReadOnlyList<string> accepted, string? text, bool caseSensitive)
    {
        var given = Normalize(text);

        if (given.Length == 0)
        {
            return 0m;
        }

        var comparison = caseSensitive ? StringComparison.Ordinal : StringComparison.OrdinalIgnoreCase;
        return accepted.Any(item => string.Equals(Normalize(item), given, comparison)) ? 1m : 0m;
    }

    private static string Normalize(string? text)
    {
        return Spaces().Replace(text ?? string.Empty, " ").Trim().TrimEnd('.', ';', ',').Trim();
    }

    private static decimal Numeric(decimal? expected, decimal? tolerance, string? text)
    {
        if (expected is null)
        {
            return 0m;
        }

        var match = Number().Match((text ?? string.Empty).Replace(",", string.Empty, StringComparison.Ordinal));

        if (!match.Success || !decimal.TryParse(match.Value, NumberStyles.Float, CultureInfo.InvariantCulture, out var given))
        {
            return 0m;
        }

        return Math.Abs(given - expected.Value) <= Math.Max(0m, tolerance ?? 0m) ? 1m : 0m;
    }

    [GeneratedRegex(@"[^A-Za-z0-9]+")]
    private static partial Regex Tokens();

    [GeneratedRegex(@"\s+")]
    private static partial Regex Spaces();

    [GeneratedRegex(@"[-+]?\d*\.?\d+(?:[eE][-+]?\d+)?")]
    private static partial Regex Number();
}
