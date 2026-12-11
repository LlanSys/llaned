using System.Globalization;
using LE.SharedKernel.Features.Review.Offline;
using LE.SharedKernel.Features.Review.Offline.Dtos;
using LE.SharedKernel.Features.Review.Scripts.Dtos;

namespace LE.UI.Rcl.Features.Review.Offline.Model;

/// <summary>Words for changes made offline, so a lecturer can compare theirs with the server's.</summary>
public static class OfflineText
{
    /// <summary>What the change was about: a question or the script.</summary>
    public static string What(OfflineChange change, ReviewScriptDetailResponse? script)
    {
        ArgumentNullException.ThrowIfNull(change);

        if (change.Kind == OfflineMarking.ApproveScript)
        {
            return "Approve script";
        }

        var label = script?.Answers.FirstOrDefault(answer => answer.Id == change.AnswerId)?.Label;
        return label is null ? "Mark" : $"Question {label}";
    }

    public static string Mine(OfflineChange change)
    {
        ArgumentNullException.ThrowIfNull(change);
        return change.Kind == OfflineMarking.ApproveScript ? "Approved" : Answer(change.Mark, change.InternalReason, change.StudentComment);
    }

    /// <summary>The server's side of a conflict, for the same question or the script's status.</summary>
    public static string? Theirs(OfflineChange change)
    {
        ArgumentNullException.ThrowIfNull(change);

        if (change.Theirs is not { } theirs)
        {
            return null;
        }

        if (change.Kind == OfflineMarking.ApproveScript)
        {
            return theirs.Status;
        }

        var answer = theirs.Answers.FirstOrDefault(item => item.Id == change.AnswerId);
        return answer is null ? "Question removed" : Answer(answer.FinalMark, answer.InternalReason, answer.StudentComment);
    }

    /// <summary>
    /// One message for a sync: what the server accepted, what waits, and which batches left this device and why. Batches
    /// removed for the same reason share one sentence.
    /// </summary>
    public static string SyncSummary(int applied, int conflicts, int refused, IReadOnlyList<OfflineRemoval> removed, IReadOnlyList<string> problems)
    {
        ArgumentNullException.ThrowIfNull(removed);
        ArgumentNullException.ThrowIfNull(problems);

        var parts = new List<string>();

        if (applied > 0)
        {
            parts.Add(applied == 1 ? "1 change accepted" : $"{applied} changes accepted");
        }

        if (conflicts > 0)
        {
            parts.Add(conflicts == 1 ? "1 conflict to settle" : $"{conflicts} conflicts to settle");
        }

        if (refused > 0)
        {
            parts.Add($"{refused} refused");
        }

        var sentences = new List<string>
        {
            parts.Count > 0 ? "Synced: " + string.Join(", ", parts) + "." : removed.Count > 0 || problems.Count > 0 ? "Synced." : "Synced. Nothing was waiting to send."
        };

        foreach (var group in removed.GroupBy(item => Sentence(item.Reason ?? "the offline copy ended")))
        {
            var courses = string.Join(", ", group.Select(item => item.Course).Distinct(StringComparer.Ordinal));
            sentences.Add(group.Count() == 1
                ? $"{courses} was removed from this device: {Lower(group.Key)}"
                : $"{group.Count()} offline batches ({courses}) were removed from this device: {Lower(group.Key)}");
        }

        sentences.AddRange(problems.Select(Sentence));
        return string.Join(" ", sentences);
    }

    /// <summary>Which sitting a copy is of, as the Review list shows it, so copies of the same exam can be told apart.</summary>
    public static string? Sitting(OfflineCheckoutResponse copy, Func<DateOnly, string> formatDate, Func<DateTimeOffset, string> formatInstant)
    {
        ArgumentNullException.ThrowIfNull(copy);
        ArgumentNullException.ThrowIfNull(formatDate);
        ArgumentNullException.ThrowIfNull(formatInstant);

        if (copy.Source == "StudentSubmission" && copy.DueAt is { } due)
        {
            return $"Student submissions due {formatInstant(due)}";
        }

        return copy.SittingDate is { } date ? $"Sitting {formatDate(date)}" : null;
    }

    /// <summary>Ends the text with exactly one full stop.</summary>
    private static string Sentence(string text)
    {
        var trimmed = text.Trim().TrimEnd('.');
        return trimmed + ".";
    }

    private static string Lower(string sentence)
    {
        return sentence.Length > 1 && char.IsUpper(sentence[0]) && !char.IsUpper(sentence[1])
            ? char.ToLowerInvariant(sentence[0]) + sentence[1..]
            : sentence;
    }

    private static string Answer(decimal? mark, string? reason, string? comment)
    {
        var parts = new List<string> { mark is { } value ? "Mark " + value.ToString("0.##", CultureInfo.InvariantCulture) : "No mark" };

        if (!string.IsNullOrWhiteSpace(reason))
        {
            parts.Add("Reason: " + reason.Trim());
        }

        if (!string.IsNullOrWhiteSpace(comment))
        {
            parts.Add("Comment: " + comment.Trim());
        }

        return string.Join(" · ", parts);
    }
}
