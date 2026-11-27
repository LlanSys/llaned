namespace LE.SharedKernel.Features.AcademicRegistry.Offerings.Dtos;

public sealed record OfferingDetailResponse(OfferingResponse Offering, IReadOnlyList<OfferingLecturerResponse> Lecturers);
