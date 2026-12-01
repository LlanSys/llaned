namespace LE.Application.Features.Intake.Grading;

/// <summary>
/// Named Intake read for Grading: a batch's exam, offering and fixed scheme version, its status and when it became
/// ready, the count of ready scripts and (when asked for) those scripts. Storage keys stay on the server.
/// </summary>
public sealed record BatchForGrading(
    Guid BatchId,
    Guid ExamId,
    Guid CourseOfferingId,
    Guid TermId,
    int SchemeVersion,
    string Status,
    DateTimeOffset? ReadyAt,
    int ReadyScripts,
    IReadOnlyList<ScriptForGrading> Scripts);
