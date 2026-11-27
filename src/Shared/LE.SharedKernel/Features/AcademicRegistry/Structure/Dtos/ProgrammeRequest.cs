namespace LE.SharedKernel.Features.AcademicRegistry.Structure.Dtos;

public sealed class ProgrammeRequest
{
    public Guid DepartmentId { get; set; }
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string Level { get; set; } = "Degree";
    public int DurationTerms { get; set; } = 8;
}
