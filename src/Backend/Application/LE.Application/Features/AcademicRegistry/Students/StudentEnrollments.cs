namespace LE.Application.Features.AcademicRegistry.Students;

/// <summary>A roster student with the offerings they are actively enrolled on. Withdrawn enrollments are left out.</summary>
public sealed record StudentEnrollments(Guid StudentId, string RegistrationNumber, string FullName, string? Email, IReadOnlyList<Guid> ActiveOfferingIds);
