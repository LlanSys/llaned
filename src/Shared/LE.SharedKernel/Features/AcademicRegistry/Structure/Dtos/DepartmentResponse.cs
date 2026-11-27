namespace LE.SharedKernel.Features.AcademicRegistry.Structure.Dtos;

public sealed record DepartmentResponse(Guid Id, Guid FacultyId, string Code, string Name, string? HeadOfDepartmentUserId);
