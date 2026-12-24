namespace LE.Application.Utilities;

/// <summary>
/// Matches typed text against the labels a picker shows when those labels come from several contexts and cannot be
/// searched in one query. Every typed word must appear in some label, in any order and ignoring case.
/// Beside other words, a single character must be a whole word of a label, so "Group A" does not match the "a" in "Algorithms".
/// </summary>
public static class LabelSearch
{
    /// <summary>The words to look for. Tokens without a letter or digit, such as the "·" between labels, are ignored.</summary>
    public static IReadOnlyList<string> Words(string? search)
    {
        return (search ?? string.Empty).Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries)
            .Where(word => word.Any(char.IsLetterOrDigit)).ToList();
    }

    public static bool Matches(IReadOnlyList<string> words, params string?[] labels)
    {
        ArgumentNullException.ThrowIfNull(words);
        ArgumentNullException.ThrowIfNull(labels);
        return words.All(word => labels.Any(label => label is not null
            && (word.Length == 1 && words.Count > 1 ? HasWholeWord(label, word[0]) : label.Contains(word, StringComparison.OrdinalIgnoreCase))));
    }

    private static bool HasWholeWord(string label, char character)
    {
        for (var index = 0; index < label.Length; index++)
        {
            if (label.AsSpan(index, 1).Equals([character], StringComparison.OrdinalIgnoreCase)
                && (index == 0 || !char.IsLetterOrDigit(label[index - 1]))
                && (index == label.Length - 1 || !char.IsLetterOrDigit(label[index + 1])))
            {
                return true;
            }
        }

        return false;
    }
}
