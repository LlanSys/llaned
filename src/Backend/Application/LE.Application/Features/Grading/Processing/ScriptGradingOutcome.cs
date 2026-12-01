using LE.Domain.Features.Grading.Scripts.Entities;

namespace LE.Application.Features.Grading.Processing;

/// <summary>The answer grades for a script, its maximum marks, a whole-script review reason (if any) and the audit.</summary>
public sealed record ScriptGradingOutcome(
    IReadOnlyList<AnswerGradeDraft> Answers,
    decimal MaxMarks,
    string? ReviewReason,
    GradingAudit Audit);
