using LE.SharedKernel.Features.IAM.Users.Dtos;

namespace LE.UI.Blazor.Features.IAM.Users.Models;

internal sealed record PasswordLoginRequest(
    string UserName,
    string Password,
    bool RememberMe,
    string? ReturnUrl,
    string DeviceFingerprint)
    : LoginRequest(UserName, Password, RememberMe, ReturnUrl, DeviceFingerprint);
