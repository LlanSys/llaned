namespace LE.Application.Features.AcademicRegistry.Students;

/// <summary>A roster student as student sign-in sees it: who they are, the roster email, and whether any enrollment is active.</summary>
public sealed record StudentSignInRecord(Guid StudentId, string RegistrationNumber, string FullName, string? Email, bool HasActiveEnrollment);
