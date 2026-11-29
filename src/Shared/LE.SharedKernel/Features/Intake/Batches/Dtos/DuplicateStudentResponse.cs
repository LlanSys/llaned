namespace LE.SharedKernel.Features.Intake.Batches.Dtos;

/// <summary>A student matched to more than one active script.</summary>
public sealed record DuplicateStudentResponse(
    Guid StudentId,
    string RegistrationNumber,
    string FullName,
    IReadOnlyList<Guid> ScriptIds);
