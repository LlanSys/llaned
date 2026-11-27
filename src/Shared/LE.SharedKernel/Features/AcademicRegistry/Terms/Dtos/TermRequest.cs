namespace LE.SharedKernel.Features.AcademicRegistry.Terms.Dtos;

public sealed class TermRequest
{
    public string Name { get; set; } = string.Empty;
    public string Kind { get; set; } = "Semester";
    public DateOnly StartsOn { get; set; }
    public DateOnly EndsOn { get; set; }
}
