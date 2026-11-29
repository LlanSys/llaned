namespace LE.SharedKernel.Features.Assessment.Exams.Dtos;

/// <summary>
/// Named Assessment read for Intake: an exam's offering, term, status and active scheme version, plus its printed
/// anchors in booklet order (empty in lists).
/// </summary>
public sealed record PublishedExamResponse(
    Guid ExamId,
    Guid CourseOfferingId,
    Guid TermId,
    string Title,
    string Kind,
    string Status,
    int SchemeVersion,
    DateOnly? ScheduledOn,
    IReadOnlyList<ExamAnchorResponse> Anchors);
