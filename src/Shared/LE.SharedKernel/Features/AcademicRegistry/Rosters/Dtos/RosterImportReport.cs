namespace LE.SharedKernel.Features.AcademicRegistry.Rosters.Dtos;

/// <summary>
/// Result of a roster file import. When any row is rejected nothing is written: <see cref="Applied"/> is false,
/// the change counts (created, updated, enrolled, already enrolled) are zero, and <see cref="RejectedRows"/> lists
/// every rejected line with its reason.
/// </summary>
public sealed record RosterImportReport(
    Guid? ImportId,
    string FileName,
    bool Applied,
    int TotalRows,
    int Created,
    int Updated,
    int Enrolled,
    int AlreadyEnrolled,
    int Rejected,
    IReadOnlyList<RosterRejectedRow> RejectedRows);
