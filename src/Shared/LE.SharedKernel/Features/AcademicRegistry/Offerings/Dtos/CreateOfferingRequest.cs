namespace LE.SharedKernel.Features.AcademicRegistry.Offerings.Dtos;

public sealed class CreateOfferingRequest
{
    public Guid CourseId { get; set; }
    public Guid TermId { get; set; }
    /// <summary>Optional. Blank means group A (the domain applies the default).</summary>
    public string? GroupCode { get; set; }
}
