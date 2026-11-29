namespace LE.SharedKernel.Features.Intake.Exceptions.Dtos;

/// <summary>A queue entry: the exception plus the script and batch it belongs to.</summary>
public sealed record ExceptionQueueItemResponse(
    IntakeExceptionResponse Exception,
    string FileName,
    string? RegistrationNumber,
    string CourseCode,
    string ExamTitle);
