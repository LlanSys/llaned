namespace LE.SharedKernel.Features.IAM.Users.Dtos;

/// <summary>A student asks for a sign-in code by registration number. The answer never says whether the number exists.</summary>
public sealed record StudentSignInCodeRequest
{
    public string RegistrationNumber { get; init; } = string.Empty;
}
