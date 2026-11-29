namespace LE.Application.Features.Assessment.Booklets.Contracts;

public sealed record BookletDocument(
    Guid ExamId,
    int SchemeVersion,
    string TenantShort,
    string CourseCode,
    string CourseTitle,
    string TermName,
    string GroupCode,
    string ExamTitle,
    string ExamKind,
    int DurationMinutes,
    string? ScheduledOn,
    string? Instructions,
    decimal TotalMarks,
    IReadOnlyList<BookletSection> Sections,
    IReadOnlyList<BookletStudent> Students);
