using LE.SharedKernel.Features.Review.Offline;
using LE.SharedKernel.Features.Review.Offline.Dtos;
using LE.SharedKernel.Features.Review.Scripts.Dtos;

namespace LE.UI.Rcl.Features.Review.Offline.Model;

/// <summary>
/// A change made offline and not yet accepted by the server. ScriptRowVersion is the script's server version when the
/// change was made, so the server can tell whether someone else changed the script since. A conflict keeps the server's
/// script (Theirs) until the lecturer keeps their change or takes the server's.
/// </summary>
public sealed class OfflineChange
{
    public string Key { get; set; } = string.Empty;

    /// <summary>SaveAnswer or ApproveScript.</summary>
    public string Kind { get; set; } = OfflineMarking.SaveAnswer;

    public Guid ScriptId
    {
        get; set;
    }

    public string ScriptRowVersion { get; set; } = string.Empty;

    public Guid? AnswerId
    {
        get; set;
    }

    public decimal? Mark
    {
        get; set;
    }

    public string? InternalReason
    {
        get; set;
    }

    public string? StudentComment
    {
        get; set;
    }

    public DateTimeOffset MadeAt
    {
        get; set;
    }

    /// <summary>Pending (waiting to sync), Conflict or Refused.</summary>
    public string State { get; set; } = OfflineChangeStates.Pending;

    /// <summary>Why the server refused the change, or that someone else changed the script.</summary>
    public string? Message
    {
        get; set;
    }

    /// <summary>The server's script when the change conflicted.</summary>
    public ReviewScriptDetailResponse? Theirs
    {
        get; set;
    }

    public OfflineChangeRequest ToRequest(Guid checkoutId)
    {
        return new OfflineChangeRequest
        {
            CheckoutId = checkoutId,
            IdempotencyKey = Key,
            Kind = Kind,
            ScriptId = ScriptId,
            ScriptRowVersion = ScriptRowVersion,
            AnswerId = AnswerId,
            Mark = Mark,
            InternalReason = InternalReason,
            StudentComment = StudentComment
        };
    }
}
