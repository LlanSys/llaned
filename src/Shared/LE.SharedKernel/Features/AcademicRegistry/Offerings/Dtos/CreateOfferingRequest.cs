namespace LE.SharedKernel.Features.AcademicRegistry.Offerings.Dtos;

public sealed class CreateOfferingRequest
{
    public Guid CourseId { get; set; }
    public Guid TermId { get; set; }
    public string? GroupCode { get; set; } = "A";
}
