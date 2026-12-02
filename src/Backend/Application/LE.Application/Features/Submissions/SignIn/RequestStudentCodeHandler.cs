using LE.Application.Features.AcademicRegistry.Students;
using LE.Application.Features.IAM.Users;
using LE.Application.Features.IAM.Users.Commands;
using LE.SharedKernel.Dtos.Common;
using LE.SharedKernel.Features.IAM.Users.Dtos;
using MediatR;
using Microsoft.Extensions.Logging;

namespace LE.Application.Features.Submissions.SignIn;

/// <summary>
/// Student sign-in orchestration across contexts: AcademicRegistry says who the student is (named query), IAM
/// provisions the account and sends the code (named command). Students who cannot sign in (unknown, no roster
/// email, no active enrollment) get a decoy challenge and the same answer.
/// </summary>
internal sealed partial class RequestStudentCodeHandler(ISender sender, ILogger<RequestStudentCodeHandler> logger)
    : IRequestHandler<RequestStudentCodeCommand, AppResponse<StudentSignInChallengeResponse>>
{
    public async Task<AppResponse<StudentSignInChallengeResponse>> Handle(RequestStudentCodeCommand request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        var student = (await sender.Send(new GetStudentForSignInQuery(request.RegistrationNumber), cancellationToken).ConfigureAwait(false)).Data;
        var challenge = StudentSignInChallenges.NewToken();

        if (student is { HasActiveEnrollment: true, Email: { Length: > 0 } email })
        {
            var issued = await sender.Send(new IssueStudentSignInCodeCommand(student.StudentId, student.FullName, email), cancellationToken)
                .ConfigureAwait(false);

            challenge = issued.Data ?? challenge;
        }
        else
        {
            LogNotEligible(logger);
        }

        return AppResponses.Success(new StudentSignInChallengeResponse(challenge, StudentSignInChallenges.Instructions));
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "A student sign-in code was requested for a registration number that cannot sign in.")]
    private static partial void LogNotEligible(ILogger logger);
}
