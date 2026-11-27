namespace LE.SharedKernel.Features.AcademicRegistry.Rosters.Dtos;

public sealed record RosterRejectedRow(int LineNumber, string? RegistrationNumber, string Reason);
