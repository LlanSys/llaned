using LE.Domain.Features.AcademicRegistry.Students.Enums;

namespace LE.Domain.Features.AcademicRegistry.Students.ReadModels;

public sealed record RosterEntry(
    Guid EnrollmentId,
    Guid StudentId,
    string RegistrationNumber,
    string FullName,
    string? Email,
    Guid? ProgrammeId,
    EnrollmentStatus Status,
    DateTimeOffset EnrolledAt);
