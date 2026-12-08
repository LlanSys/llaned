using LE.Domain.Shared.Contracts.Common;

namespace LE.Domain.Features.Review.Scripts.Events;

/// <summary>A lecturer approved the marks of one script.</summary>
public sealed record ScriptApprovedEvent(
    Guid ScriptReviewId,
    Guid BatchReviewId,
    Guid ScriptId,
    Guid StudentId,
    decimal TotalMarks,
    decimal MaxMarks,
    DateTimeOffset OccurredAt) : IDomainEvent;
