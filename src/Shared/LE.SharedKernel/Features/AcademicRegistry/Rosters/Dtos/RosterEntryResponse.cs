namespace LE.SharedKernel.Features.AcademicRegistry.Rosters.Dtos;

public sealed record RosterEntryResponse(
    Guid EnrollmentId,
    Guid StudentId,
    string RegistrationNumber,
    string FullName,
    string? Email,
    string Status,
    DateTimeOffset EnrolledAt);
