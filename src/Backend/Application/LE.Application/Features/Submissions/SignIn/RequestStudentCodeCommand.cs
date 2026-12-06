using LE.Application.Contracts.Interfaces.Common;
using LE.SharedKernel.Dtos.Common;
using LE.SharedKernel.Features.IAM.Users.Dtos;
using MediatR;

namespace LE.Application.Features.Submissions.SignIn;

/// <summary>
/// A student asks for a sign-in code by registration number. The answer is the same whether or not the number is
/// on a roster, has an email, or belongs to a withdrawn student.
/// </summary>
public sealed record RequestStudentCodeCommand(string RegistrationNumber) : IRequest<AppResponse<StudentSignInChallengeResponse>>, INoCacheInvalidation;
