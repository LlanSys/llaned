namespace LE.SharedKernel.Features.Submissions.Marks.Dtos;

/// <summary>A student's released total for one exam.</summary>
public sealed record StudentMarkResponse(
    Guid Id,
    string ExamTitle,
    string CourseCode,
    string CourseTitle,
    string TermName,
    decimal TotalMarks,
    decimal MaxMarks,
    DateTimeOffset ReleasedAt);
