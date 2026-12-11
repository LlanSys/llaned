using System.Globalization;
using LE.SharedKernel.Features.Review.Batches.Dtos;
using LE.SharedKernel.Features.Review.Offline;
using LE.SharedKernel.Features.Review.Scripts.Dtos;

namespace LE.UI.Rcl.Features.Review.Offline.Model;

/// <summary>
/// The review rules applied on the device, so a lecturer marking offline sees their marks at once and is told straight
/// away what the server would refuse. They follow the server's rules (ScriptReview and AnswerReview); the server still
/// checks every change when it syncs.
/// </summary>
public static class LocalReview
{
    public const int ReasonMaxLength = 500;
    public const int CommentMaxLength = 1000;

    /// <summary>Saves one answer's mark and comments on the script. Error says why it cannot be saved.</summary>
    public static LocalResult SaveAnswer(ReviewScriptDetailResponse script, Guid answerId, decimal? mark, string? reason, string? comment)
    {
        ArgumentNullException.ThrowIfNull(script);

        if (Editable(script) is { } refusal)
        {
            return LocalResult.Refused(refusal);
        }

        var answer = script.Answers.FirstOrDefault(item => item.Id == answerId);

        if (answer is null)
        {
            return LocalResult.Refused("This question is no longer part of the script.");
        }

        decimal? rounded = mark is { } given ? Marks(given) : null;

        if (rounded < 0m || rounded > answer.MaxMarks)
        {
            return LocalResult.Refused($"The mark for question {answer.Label} must be between 0 and {Format(answer.MaxMarks)}.");
        }

        var cleanReason = Clean(reason);
        var cleanComment = Clean(comment);

        if (cleanReason?.Length > ReasonMaxLength)
        {
            return LocalResult.Refused($"The reason must be {ReasonMaxLength} characters or fewer.");
        }

        if (cleanComment?.Length > CommentMaxLength)
        {
            return LocalResult.Refused($"The comment must be {CommentMaxLength} characters or fewer.");
        }

        if (rounded is not null && answer.SuggestedMark is not null && rounded != answer.SuggestedMark && cleanReason is null)
        {
            return LocalResult.Refused($"Give a reason for changing the mark of question {answer.Label}.");
        }

        var decision = rounded is null ? "Pending" : rounded == answer.SuggestedMark ? "Accepted" : "Overridden";
        var saved = answer with
        {
            FinalMark = rounded,
            Decision = decision,
            InternalReason = cleanReason,
            StudentComment = cleanComment
        };

        var answers = script.Answers.Select(item => item.Id == answerId ? saved : item).ToList();
        return LocalResult.Done(script with
        {
            Answers = answers,
            TotalMarks = Marks(answers.Sum(item => item.FinalMark ?? 0m))
        });
    }

    /// <summary>Approves the script once every flag is settled, every answer marked and the total within the maximum.</summary>
    public static LocalResult Approve(ReviewScriptDetailResponse script)
    {
        ArgumentNullException.ThrowIfNull(script);

        if (Editable(script) is { } refusal)
        {
            return LocalResult.Refused(refusal);
        }

        if (script.Answers.Any(answer => answer.IsFlagged && answer.Decision == "Pending"))
        {
            return LocalResult.Refused("Settle every flagged answer before approving.");
        }

        if (script.Answers.Any(answer => answer.FinalMark is null))
        {
            return LocalResult.Refused("Mark every answer before approving.");
        }

        if (script.Answers.Count == 0)
        {
            return LocalResult.Refused("This script has no answers to approve.");
        }

        if (script.TotalMarks > script.MaxMarks)
        {
            return LocalResult.Refused($"The marks add up to more than the exam's {Format(script.MaxMarks)}.");
        }

        return LocalResult.Done(script with
        {
            Status = "Approved"
        });
    }

    /// <summary>One change applied to the script.</summary>
    public static LocalResult Apply(ReviewScriptDetailResponse script, OfflineChange change)
    {
        ArgumentNullException.ThrowIfNull(change);

        return change.Kind switch
        {
            OfflineMarking.SaveAnswer => SaveAnswer(script, change.AnswerId ?? Guid.Empty, change.Mark, change.InternalReason, change.StudentComment),
            OfflineMarking.ApproveScript => Approve(script),
            _ => LocalResult.Refused("A change is a saved mark or an approval.")
        };
    }

    /// <summary>
    /// The script as the lecturer sees it on the device: the server's script with their changes still to sync (and those in
    /// conflict) on top. A change that no longer fits is left out; the server decides it when it syncs. Steps that stay
    /// online are switched off.
    /// </summary>
    public static ReviewScriptDetailResponse View(ReviewScriptDetailResponse script, IEnumerable<OfflineChange> changes, bool canEdit)
    {
        ArgumentNullException.ThrowIfNull(script);
        ArgumentNullException.ThrowIfNull(changes);

        var view = script;

        foreach (var change in changes.Where(item => item.ScriptId == script.Id && item.State != OfflineChangeStates.Refused))
        {
            view = Apply(view, change).Script ?? view;
        }

        var permissions = script.Permissions;
        return view with
        {
            HasNewGrade = false,
            Verdict = null,
            VerdictComment = null,
            Permissions = new ReviewPermissionsResponse(canEdit && permissions.CanMark, CanModerate: false, CanRelease: false, CanReopen: false,
                permissions.HelpedMark)
        };
    }

    /// <summary>The batch as the lecturer sees it on the device, with each script's marks, flags and approval as they stand here.</summary>
    public static ReviewBatchDetailResponse BatchView(ReviewBatchDetailResponse batch, IReadOnlyCollection<ReviewScriptDetailResponse> scripts, bool canEdit)
    {
        ArgumentNullException.ThrowIfNull(batch);
        ArgumentNullException.ThrowIfNull(scripts);

        var byId = scripts.ToDictionary(script => script.Id);
        var rows = batch.Scripts.Select(row => byId.TryGetValue(row.Id, out var script) ? row with
        {
            Status = script.Status,
            TotalMarks = script.TotalMarks,
            MaxMarks = script.MaxMarks,
            Flags = script.Answers.Count(answer => answer.IsFlagged && answer.Decision == "Pending"),
            MissingMarks = script.Answers.Count(answer => answer.FinalMark is null),
            HasNewGrade = false
        } : row).ToList();

        var flags = rows.Where(row => byId.ContainsKey(row.Id)).SelectMany(row => byId[row.Id].Answers
            .Where(answer => answer.IsFlagged && answer.Decision == "Pending")
            .Select(answer => new ReviewFlagResponse(row.Id, answer.Id, row.RegistrationNumber, row.StudentName, answer.Label, answer.FlagReason))).ToList();

        var permissions = batch.Permissions;
        return batch with
        {
            Summary = batch.Summary with
            {
                Approved = rows.Count(row => row.Status == "Approved"),
                Flagged = rows.Count(row => row.Flags > 0),
                WaitsForYou = false
            },
            Scripts = rows,
            Flags = flags,
            Sample = [],
            Permissions = new ReviewPermissionsResponse(canEdit && permissions.CanMark, CanModerate: false, CanRelease: false, CanReopen: false,
                permissions.HelpedMark)
        };
    }

    /// <summary>Marks are kept to two decimals, rounding halves away from zero, as on the server.</summary>
    public static decimal Marks(decimal value)
    {
        return Math.Round(value, 2, MidpointRounding.AwayFromZero);
    }

    private static string? Editable(ReviewScriptDetailResponse script)
    {
        if (script.IsLocked)
        {
            return "These marks are locked. The batch must be returned or reopened first.";
        }

        return script.Status == "Approved" ? "This script is approved. Reopen it online to change it." : null;
    }

    private static string? Clean(string? value)
    {
        var trimmed = value?.Trim();
        return string.IsNullOrEmpty(trimmed) ? null : trimmed;
    }

    private static string Format(decimal value)
    {
        return value.ToString("0.##", CultureInfo.InvariantCulture);
    }
}
