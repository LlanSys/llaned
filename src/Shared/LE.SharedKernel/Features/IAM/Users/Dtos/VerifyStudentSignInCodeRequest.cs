namespace LE.SharedKernel.Features.IAM.Users.Dtos;

/// <summary>The challenge from the code request and the six-digit code from the email.</summary>
public sealed record VerifyStudentSignInCodeRequest
{
    public string ChallengeId { get; init; } = string.Empty;
    public string Code { get; init; } = string.Empty;
    public string? DeviceFingerprint
    {
        get; init;
    }
}
