namespace LE.SharedKernel.Features.AcademicRegistry.Structure.Dtos;

public sealed class CourseRequest
{
    public Guid DepartmentId { get; set; }
    public string Code { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public int CreditHours { get; set; } = 3;
}
