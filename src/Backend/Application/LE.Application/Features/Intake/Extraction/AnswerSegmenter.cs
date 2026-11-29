using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using LE.Application.Features.Intake.Contracts;
using LE.Domain.Features.Intake.Scripts.Entities;
using LE.SharedKernel.Features.Assessment.Exams.Dtos;

namespace LE.Application.Features.Intake.Extraction;

/// <summary>
/// Splits a script's lines into answers using the booklet layout: each answer sits under its printed label and
/// stem ("1 Explain...", "(a) Define..."), up to the next printed label. Repeated page headers and footers are
/// dropped first. A target whose label cannot be found gets an empty answer with zero confidence, so a person
/// checks it; a found but blank answer keeps the confidence of the line that anchored it.
/// </summary>
public static partial class AnswerSegmenter
{
    private const int StemPrefixWords = 3;

    public static IReadOnlyList<AnswerReading> Segment(IReadOnlyList<ExtractedLine> lines, IReadOnlyList<ExamAnchorResponse> anchors)
    {
        ArgumentNullException.ThrowIfNull(lines);
        ArgumentNullException.ThrowIfNull(anchors);

        var content = WithoutPageChrome(lines);
        var found = new int?[anchors.Count];
        var cursor = 0;

        for (var index = 0; index < anchors.Count; index++)
        {
            var position = Find(content, anchors[index], cursor);

            if (position is { } line)
            {
                found[index] = line;
                cursor = line + 1;
            }
        }

        var answers = new List<AnswerReading>();

        for (var index = 0; index < anchors.Count; index++)
        {
            var anchor = anchors[index];

            if (!anchor.IsGradable)
            {
                continue;
            }

            if (found[index] is not { } start)
            {
                answers.Add(new AnswerReading(anchor.QuestionId, anchor.PartId, anchor.Label, string.Empty, 0m, string.Empty));
                continue;
            }

            var end = content.Count;

            for (var next = index + 1; next < anchors.Count; next++)
            {
                if (found[next] is { } boundary)
                {
                    end = boundary;
                    break;
                }
            }

            answers.Add(Read(anchor, content, start, end));
        }

        return answers;
    }

    internal static string Normalize(string value)
    {
        var builder = new StringBuilder(value.Length);

        foreach (var character in value.Normalize(NormalizationForm.FormKC))
        {
            if (char.IsLetterOrDigit(character))
            {
                builder.Append(char.ToLowerInvariant(character));
            }
            else if (char.IsWhiteSpace(character) || character is '(' or ')' or '.' or ',' or ':' or ';' or '?' or '-')
            {
                builder.Append(' ');
            }
        }

        return MultipleSpaces().Replace(builder.ToString(), " ").Trim();
    }

    private static List<ExtractedLine> WithoutPageChrome(IReadOnlyList<ExtractedLine> lines)
    {
        var pages = lines.Select(line => line.Page).Distinct().Count();
        var repeated = pages < 2
            ? []
            : lines.GroupBy(line => Normalize(line.Text)).Where(group => group.Key.Length > 0 && group.Select(line => line.Page).Distinct().Count() >= 2)
                .Select(group => group.Key).ToHashSet(StringComparer.Ordinal);

        return lines.Where(line => !string.IsNullOrWhiteSpace(line.Text) && !Footer().IsMatch(line.Text.Trim())
            && !ChoiceRule().IsMatch(line.Text.Trim()) && !repeated.Contains(Normalize(line.Text))).ToList();
    }

    private static int? Find(List<ExtractedLine> content, ExamAnchorResponse anchor, int cursor)
    {
        var label = Normalize(anchor.PrintedLabel);
        var stem = Normalize(anchor.Stem).Split(' ', StringSplitOptions.RemoveEmptyEntries);
        var prefix = string.Join(' ', stem.Take(StemPrefixWords));

        if (label.Length == 0)
        {
            var title = string.Join(' ', stem);

            for (var index = cursor; index < content.Count; index++)
            {
                if (title.Length > 0 && string.Equals(Normalize(content[index].Text), title, StringComparison.Ordinal))
                {
                    return index;
                }
            }

            return null;
        }

        for (var index = cursor; index < content.Count; index++)
        {
            var text = Normalize(content[index].Text);

            if (!StartsWithToken(text, label))
            {
                continue;
            }

            var rest = text[label.Length..].Trim();
            var following = index + 1 < content.Count ? Normalize(content[index + 1].Text) : string.Empty;

            if (prefix.Length == 0 || rest.StartsWith(prefix, StringComparison.Ordinal)
                || (rest.Length == 0 && following.StartsWith(prefix, StringComparison.Ordinal)))
            {
                return index;
            }
        }

        var printed = anchor.PrintedLabel.Trim();

        for (var index = cursor; index < content.Count; index++)
        {
            var text = content[index].Text.TrimStart();

            if (text.StartsWith(printed + " ", StringComparison.OrdinalIgnoreCase) || string.Equals(text.Trim(), printed, StringComparison.OrdinalIgnoreCase))
            {
                return index;
            }
        }

        return null;
    }

    private static AnswerReading Read(ExamAnchorResponse anchor, List<ExtractedLine> content, int start, int end)
    {
        var segment = content.Skip(start).Take(end - start).ToList();
        var pages = string.Join(',', segment.Select(line => line.Page).Distinct().OrderBy(page => page).Select(page => page.ToString(CultureInfo.InvariantCulture)));
        var confidence = segment.Min(line => line.Confidence);

        if (anchor.Type is "Mcq" or "MultiSelect" or "TrueFalse")
        {
            var chosen = Choices(anchor, segment);
            return new AnswerReading(anchor.QuestionId, anchor.PartId, anchor.Label, chosen, confidence, pages);
        }

        var words = segment.SelectMany(line => line.Text.Split(' ', StringSplitOptions.RemoveEmptyEntries)).ToList();
        var skip = LeadingWords(words, Normalize(anchor.PrintedLabel).Split(' ', StringSplitOptions.RemoveEmptyEntries));
        skip += LeadingWords(words.Skip(skip).ToList(), Normalize(anchor.Stem).Split(' ', StringSplitOptions.RemoveEmptyEntries));
        var text = Marks().Replace(string.Join(' ', words.Skip(skip)), string.Empty);
        text = MultipleSpaces().Replace(text, " ").Trim();
        return new AnswerReading(anchor.QuestionId, anchor.PartId, anchor.Label, text, confidence, pages);
    }

    /// <summary>Counts how many leading words match the expected normalised words, ignoring words that normalise to nothing.</summary>
    private static int LeadingWords(List<string> words, string[] expected)
    {
        var consumed = 0;
        var matched = 0;

        while (consumed < words.Count && matched < expected.Length)
        {
            var parts = Normalize(words[consumed]).Split(' ', StringSplitOptions.RemoveEmptyEntries);

            if (parts.Length == 0)
            {
                consumed++;
                continue;
            }

            if (matched + parts.Length > expected.Length || !parts.SequenceEqual(expected.Skip(matched).Take(parts.Length), StringComparer.Ordinal))
            {
                break;
            }

            matched += parts.Length;
            consumed++;
        }

        return matched == 0 ? 0 : consumed;
    }

    private static string Choices(ExamAnchorResponse anchor, IReadOnlyList<ExtractedLine> segment)
    {
        var selected = new List<string>();

        foreach (var line in segment)
        {
            foreach (Match match in TickedBox().Matches(line.Text))
            {
                var value = match.Groups["value"].Value.Trim().TrimEnd('.');

                if (anchor.Type == "TrueFalse")
                {
                    if (value.StartsWith("True", StringComparison.OrdinalIgnoreCase))
                    {
                        selected.Add("True");
                    }
                    else if (value.StartsWith("False", StringComparison.OrdinalIgnoreCase))
                    {
                        selected.Add("False");
                    }

                    continue;
                }

                var option = value.Split('.', ' ')[0];

                if (anchor.OptionLabels.Contains(option, StringComparer.OrdinalIgnoreCase))
                {
                    selected.Add(option.ToUpperInvariant());
                }
            }
        }

        return string.Join(',', selected.Distinct(StringComparer.Ordinal));
    }

    private static bool StartsWithToken(string text, string token)
    {
        return text.StartsWith(token, StringComparison.Ordinal) && (text.Length == token.Length || text[token.Length] == ' ');
    }

    [GeneratedRegex(@"^Page \d+ of \d+$", RegexOptions.IgnoreCase)]
    private static partial Regex Footer();

    [GeneratedRegex(@"^Answer any \d+ of the \d+ questions in this section\.?$", RegexOptions.IgnoreCase)]
    private static partial Regex ChoiceRule();

    [GeneratedRegex(@"\[\s*\d+(\.\d+)?\s*\]")]
    private static partial Regex Marks();

    [GeneratedRegex(@"\[\s*[xX✓✔/\\*]\s*\]\s*(?<value>[A-Za-z]+\.?)")]
    private static partial Regex TickedBox();

    [GeneratedRegex(@"\s+")]
    private static partial Regex MultipleSpaces();
}
