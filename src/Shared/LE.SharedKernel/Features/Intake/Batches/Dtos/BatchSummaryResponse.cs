namespace LE.SharedKernel.Features.Intake.Batches.Dtos;

/// <summary>An intake batch with its offering labels and progress counts.</summary>
public sealed record BatchSummaryResponse(
    Guid Id,
    Guid ExamId,
    string ExamTitle,
    Guid CourseOfferingId,
    string CourseCode,
    string CourseTitle,
    string TermName,
    string GroupCode,
    string PaperKind,
    string? Venue,
    DateOnly SittingDate,
    int ExpectedScriptCount,
    int ReceivedScriptCount,
    int OpenExceptionCount,
    string Status,
    int SchemeVersion,
    int Revision,
    DateTimeOffset CreatedAt);
