namespace LE.SharedKernel.Features.AcademicRegistry.Rosters.Dtos;

public sealed class EnrollStudentRequest
{
    public string RegistrationNumber { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;
    public string? Email { get; set; }
    public string? ProgrammeCode { get; set; }
}
