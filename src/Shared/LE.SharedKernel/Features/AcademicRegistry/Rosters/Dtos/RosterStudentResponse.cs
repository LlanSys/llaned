namespace LE.SharedKernel.Features.AcademicRegistry.Rosters.Dtos;

public sealed record RosterStudentResponse(Guid StudentId, string RegistrationNumber, string FullName);
