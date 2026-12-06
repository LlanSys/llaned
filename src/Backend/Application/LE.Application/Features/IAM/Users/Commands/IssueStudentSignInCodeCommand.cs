using LE.Application.Contracts.Interfaces.Common;
using LE.SharedKernel.Dtos.Common;
using MediatR;

namespace LE.Application.Features.IAM.Users.Commands;

/// <summary>
/// Finds or creates the student account for a roster student, gives it the Student role and emails a Login code.
/// Returns an opaque challenge in every case, so the caller can answer the same way whatever happened.
/// </summary>
public sealed record IssueStudentSignInCodeCommand(Guid StudentId, string FullName, string Email) : IRequest<AppResponse<string>>, INoCacheInvalidation;
