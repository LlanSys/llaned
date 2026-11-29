namespace LE.SharedKernel.Features.Intake.Batches.Dtos;

/// <summary>A published exam the caller can open a batch for.</summary>
public sealed record IntakeExamOptionResponse(
    Guid ExamId,
    string Title,
    string Kind,
    Guid CourseOfferingId,
    string CourseCode,
    string CourseTitle,
    string TermName,
    string GroupCode,
    DateOnly? ScheduledOn,
    int SchemeVersion);
