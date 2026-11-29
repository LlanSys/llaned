namespace LE.SharedKernel.Features.Assessment.Exams.Dtos;

public sealed record ExamSummaryResponse(
    Guid Id,
    Guid CourseOfferingId,
    string CourseCode,
    string CourseTitle,
    string TermName,
    string GroupCode,
    string Title,
    string Kind,
    string Status,
    decimal TotalMarks,
    DateOnly? ScheduledOn,
    int CurrentSchemeVersion,
    int Revision);
