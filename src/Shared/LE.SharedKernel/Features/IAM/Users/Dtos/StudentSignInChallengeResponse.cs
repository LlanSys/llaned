namespace LE.SharedKernel.Features.IAM.Users.Dtos;

/// <summary>
/// The same answer for every registration number: an opaque challenge to send back with the code, and the fixed
/// instructions. Whether a code was really sent is not disclosed.
/// </summary>
public sealed record StudentSignInChallengeResponse(string ChallengeId, string Message);
