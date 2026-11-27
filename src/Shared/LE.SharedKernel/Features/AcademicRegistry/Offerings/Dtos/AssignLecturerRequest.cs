namespace LE.SharedKernel.Features.AcademicRegistry.Offerings.Dtos;

/// <summary>Assigns an IAM user, referenced by its stable user identifier, to an offering.</summary>
public sealed class AssignLecturerRequest
{
    public string UserId { get; set; } = string.Empty;
    public string Role { get; set; } = "Lead";
}
