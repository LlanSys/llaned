namespace LE.SharedKernel.Features.AcademicRegistry.Offerings.Dtos;

/// <summary>Invites someone without an account as a lecturer and adds them to an offering in one step.</summary>
public sealed class InviteLecturerRequest
{
    public string FirstName { get; set; } = string.Empty;
    public string LastName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string Role { get; set; } = "Lead";
}
