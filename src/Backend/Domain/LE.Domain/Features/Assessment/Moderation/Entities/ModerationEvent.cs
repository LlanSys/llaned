using System.Diagnostics.CodeAnalysis;
using LE.Domain.Features.Assessment.Common;
using LE.Domain.Features.Assessment.Moderation.Enums;

namespace LE.Domain.Features.Assessment.Moderation.Entities;

/// <summary>Append-only audit of each workflow step.</summary>
public class ModerationEvent : AssessmentEntity
{
    [SetsRequiredMembers]
    protected ModerationEvent()
    {
    }

    [SetsRequiredMembers]

    internal ModerationEvent(Guid examId, ModerationAction action, string actorId, string? comment, DateTimeOffset at, int? schemeVersion)
    {
        ExamId = examId;
        Action = action;
        ActorId = actorId;
        Comment = comment;
        At = at;
        SchemeVersion = schemeVersion;
    }

    public Guid ExamId { get; private set; }
    public ModerationAction Action { get; private set; }
    public string ActorId { get; private set; } = string.Empty;
    public string? Comment { get; private set; }
    public DateTimeOffset At { get; private set; }
    public int? SchemeVersion { get; private set; }
}
