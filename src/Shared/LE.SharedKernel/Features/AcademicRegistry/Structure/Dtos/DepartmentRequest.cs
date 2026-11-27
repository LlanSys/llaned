namespace LE.SharedKernel.Features.AcademicRegistry.Structure.Dtos;

public sealed class DepartmentRequest
{
    public Guid FacultyId { get; set; }
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string? HeadOfDepartmentUserId { get; set; }
}
