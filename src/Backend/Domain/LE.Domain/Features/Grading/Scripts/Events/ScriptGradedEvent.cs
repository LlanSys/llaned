using LE.Domain.Shared.Contracts.Common;

namespace LE.Domain.Features.Grading.Scripts.Events;

/// <summary>A script received a grade (possibly flagged for review).</summary>
public sealed record ScriptGradedEvent(
    Guid ScriptGradeId,
    Guid RunId,
    Guid ScriptId,
    Guid StudentId,
    int SchemeVersion,
    decimal TotalMarks,
    decimal MaxMarks,
    bool NeedsReview,
    DateTimeOffset OccurredAt) : IDomainEvent;
