namespace LE.SharedKernel.Features.AcademicRegistry.Rosters.Dtos;

/// <summary>
/// Result of a roster file import. When any row is rejected nothing is applied, so the counts describe
/// what the file would change and <see cref="Applied"/> is false.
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
