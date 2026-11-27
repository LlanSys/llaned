namespace LE.Domain.Features.AcademicRegistry.Students.Entities;

public sealed record RosterImportCounts(
    int TotalRows,
    int Created,
    int Updated,
    int Enrolled,
    int AlreadyEnrolled,
    int Rejected);
