using LE.Application.Contracts.Interfaces.Common;
using LE.SharedKernel.Features.IAM.Users.Dtos;
using LE.SharedKernel.Dtos.Common;
using MediatR;
using System;
using System.Collections.Generic;
using System.Text;

namespace LE.Application.Features.IAM.Users.Commands;


/// <param name="Request">The code to check.</param>
/// <param name="FromStudentSignIn">
/// True only when the student sign-in flow has already resolved its own server-side challenge to this account. Students
/// have no password, so there is no first-factor challenge to present. Ignored for any account that is not a student.
/// </param>
public record VerifyEmailOtpCommand(VerifyEmailOtpRequest Request, bool FromStudentSignIn = false) : IRequest<AppResponse<VerifyEmailOtpResponse>>, INoCacheInvalidation;
