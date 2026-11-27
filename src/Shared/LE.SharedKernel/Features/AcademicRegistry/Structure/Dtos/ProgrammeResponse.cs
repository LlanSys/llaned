namespace LE.SharedKernel.Features.AcademicRegistry.Structure.Dtos;

public sealed record ProgrammeResponse(Guid Id, Guid DepartmentId, string Code, string Name, string Level, int DurationTerms);
