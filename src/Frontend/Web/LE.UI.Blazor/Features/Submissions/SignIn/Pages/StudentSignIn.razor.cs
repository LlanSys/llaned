using LE.SharedKernel.Features.IAM.Users.Dtos;
using LE.SharedKernel.Features.Submissions;
using LE.UI.Blazor.Features.IAM.Users.Contracts.Interfaces;
using LE.UI.Blazor.Features.Shared.Messaging;
using LE.UI.Blazor.Features.Submissions.SignIn.Models;
using Microsoft.AspNetCore.Components;

namespace LE.UI.Blazor.Features.Submissions.SignIn.Pages;

/// <summary>
/// Student sign-in: registration number, then the code emailed to the roster address. The page shows the same
/// instructions whatever the registration number, as the API does.
/// </summary>
public partial class StudentSignIn
{
    private readonly StudentCodeRequestModel _request = new();
    private readonly StudentCodeVerifyModel _verify = new();
    private StudentSignInChallengeResponse? _challenge;
    private string? _message;
    private bool _busy;

    [Inject]
    private IAuthService AuthService { get; set; } = default!;

    [Inject]
    private IAuthSession AuthSession { get; set; } = default!;

    [Inject]
    private NavigationManager Navigation { get; set; } = default!;

    private async Task RequestCodeAsync()
    {
        _busy = true;
        _message = null;
        var response = await AuthService.RequestStudentCodeAsync(new StudentSignInCodeRequest { RegistrationNumber = _request.RegistrationNumber.Trim() });
        _busy = false;

        if (!response.IsSuccess || response.Data is null)
        {
            _message = UserMessageSanitizer.Normalize(response.Message, "Sign-in codes cannot be sent right now. Please try again.");
            return;
        }

        _challenge = response.Data;
        _verify.Code = string.Empty;
    }

    private async Task VerifyCodeAsync()
    {
        if (_challenge is null)
        {
            return;
        }

        _busy = true;
        _message = null;
        var response = await AuthSession.SignInStudentAsync(new VerifyStudentSignInCodeRequest
        {
            ChallengeId = _challenge.ChallengeId,
            Code = _verify.Code.Trim(),
            DeviceFingerprint = "student-web"
        });

        _busy = false;

        if (!response.IsSuccess)
        {
            _message = UserMessageSanitizer.Normalize(response.Message, "The code is wrong or has expired. Request a new code.");
            return;
        }

        Navigation.NavigateTo(SubmissionsAccess.StudentPage);
    }

    private void StartOver()
    {
        _challenge = null;
        _message = null;
        _verify.Code = string.Empty;
    }
}
