namespace LE.SharedKernel.Features.AcademicRegistry.Offerings.Dtos;

/// <summary>
/// Offering labels plus one user's standing on it: their lecturer role (Lead, Assistant, Moderator or null)
/// and whether they head the course's department. Used by other contexts for row-level authorization.
/// </summary>
public sealed record OfferingAccessResponse(
    Guid OfferingId,
    Guid CourseId,
    string CourseCode,
    string CourseTitle,
    Guid TermId,
    string TermName,
    string GroupCode,
    string Status,
    string? LecturerRole,
    bool IsHeadOfDepartment);
