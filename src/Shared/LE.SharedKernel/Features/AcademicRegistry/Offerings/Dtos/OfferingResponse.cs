namespace LE.SharedKernel.Features.AcademicRegistry.Offerings.Dtos;

public sealed record OfferingResponse(
    Guid Id,
    Guid CourseId,
    string CourseCode,
    string CourseTitle,
    Guid TermId,
    string TermName,
    string GroupCode,
    string Status,
    int LecturerCount);
