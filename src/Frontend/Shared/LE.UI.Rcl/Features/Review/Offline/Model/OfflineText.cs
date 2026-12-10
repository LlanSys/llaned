using System.Globalization;
using LE.SharedKernel.Features.Review.Offline;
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
