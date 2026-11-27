namespace LE.SharedKernel.Features.AcademicRegistry.Offerings.Dtos;

public sealed record OfferingLecturerResponse(string UserId, string Role, DateTimeOffset AssignedAt);
