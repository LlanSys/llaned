using LE.Application.Contracts.Interfaces.Common;
using LE.SharedKernel.Dtos.Common;
using LE.SharedKernel.Features.IAM.Users.Dtos;
using MediatR;

namespace LE.Application.Features.IAM.Users.Commands;

/// <summary>Completes student sign-in: the challenge names the account, the emailed Login code proves it, and a session is issued.</summary>
public sealed record VerifyStudentSignInCodeCommand(VerifyStudentSignInCodeRequest Request) : IRequest<AppResponse<LoginResponse>>, INoCacheInvalidation;
