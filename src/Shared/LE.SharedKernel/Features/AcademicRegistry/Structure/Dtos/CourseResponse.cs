namespace LE.SharedKernel.Features.AcademicRegistry.Structure.Dtos;

public sealed record CourseResponse(Guid Id, Guid DepartmentId, string Code, string Title, int CreditHours);
