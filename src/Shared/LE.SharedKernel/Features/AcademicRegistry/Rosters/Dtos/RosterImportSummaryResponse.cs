namespace LE.SharedKernel.Features.AcademicRegistry.Rosters.Dtos;

public sealed record RosterImportSummaryResponse(
    Guid Id,
    string FileName,
    int TotalRows,
    int Created,
    int Updated,
    int Enrolled,
    int AlreadyEnrolled,
    string ImportedBy,
    DateTimeOffset ImportedAt);
