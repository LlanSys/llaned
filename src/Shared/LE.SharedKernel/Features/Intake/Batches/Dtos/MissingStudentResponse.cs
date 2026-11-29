namespace LE.SharedKernel.Features.Intake.Batches.Dtos;

/// <summary>A roster student with no active script in the batch.</summary>
public sealed record MissingStudentResponse(
    Guid StudentId,
    string RegistrationNumber,
    string FullName);
