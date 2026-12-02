using Asp.Versioning;
using LE.Api.Common.Controllers;
using LE.Application.Features.IAM.Users.Commands;
using LE.Application.Features.Submissions.SignIn;
using LE.SharedKernel.Features.IAM.Users.Dtos;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace LE.Api.Features.Submissions.SignIn.Controllers;

/// <summary>
/// Student sign-in: a registration number, then the six-digit code emailed to the roster address. Both answers are
/// uniform, so neither reveals whether a registration number exists.
/// </summary>
[ApiVersion("1.0")]
[Route("api/v{version:apiVersion}/iam/auth/student")]
[ApiController]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class StudentAuthController(ISender sender) : BaseController
{
    [HttpPost("request-code")]
    [AllowAnonymous]
    [EnableRateLimiting("TwoFactorPolicy")]
    public async Task<IActionResult> RequestCode([FromBody] StudentSignInCodeRequest request, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(request);
        return HandleResponse(await sender.Send(new RequestStudentCodeCommand(request.RegistrationNumber), ct).ConfigureAwait(false));
    }

    [HttpPost("verify-code")]
    [AllowAnonymous]
    [EnableRateLimiting("TwoFactorPolicy")]
    public async Task<IActionResult> VerifyCode([FromBody] VerifyStudentSignInCodeRequest request, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(request);
        return HandleResponse(await sender.Send(new VerifyStudentSignInCodeCommand(request), ct).ConfigureAwait(false));
    }
}
