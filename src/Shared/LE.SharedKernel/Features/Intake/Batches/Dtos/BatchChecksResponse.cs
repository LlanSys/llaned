namespace LE.SharedKernel.Features.Intake.Batches.Dtos;

/// <summary>Checks computed on demand: received against expected, duplicates and roster students with no script.</summary>
public sealed record BatchChecksResponse(
    int Expected,
    int Received,
    int Ready,
    int Excluded,
    int OpenExceptions,
    IReadOnlyList<MissingStudentResponse> MissingStudents,
    IReadOnlyList<DuplicateStudentResponse> Duplicates);
