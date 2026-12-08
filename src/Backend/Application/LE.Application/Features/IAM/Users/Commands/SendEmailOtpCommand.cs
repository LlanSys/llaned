using LE.Application.Contracts.Interfaces.Common;
using LE.SharedKernel.Features.IAM.Users.Dtos;
using LE.SharedKernel.Dtos.Common;
using MediatR;
using System;
using System.Collections.Generic;
using System.Text;

namespace LE.Application.Features.IAM.Users.Commands;


/// <param name="Request">The code to send.</param>
/// <param name="FromServerFlow">
/// True only when the server itself sends the code (forgot password, student sign-in). The public endpoint leaves it false and may then
/// send only a login code, with the sign-in challenge.
/// </param>
public record SendEmailOtpCommand(SendEmailOtpRequest Request, bool FromServerFlow = false) : IRequest<AppResponse<SendEmailOtpResponse>>, INoCacheInvalidation;
