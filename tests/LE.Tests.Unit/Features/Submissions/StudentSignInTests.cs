using LE.Application.Features.AcademicRegistry.Students;
using LE.Application.Features.IAM.Users;
using LE.Application.Features.IAM.Users.Commands;
using LE.Application.Features.Submissions.SignIn;
using LE.SharedKernel.Dtos.Common;
using MediatR;
using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute;

namespace LE.Tests.Unit.Features.Submissions;

/// <summary>The request-code answer never tells which registration numbers exist, have an email or can sign in.</summary>
public sealed class StudentSignInTests
{
    [Fact]
    public async Task EveryRegistrationNumberGetsTheSameAnswerAndOnlyEligibleStudentsGetACode()
    {
        var eligible = new StudentSignInRecord(Guid.CreateVersion7(), "CSC/1", "Jane Wanjiru", "jane@example.test", true);
        var noEmail = eligible with
        {
            StudentId = Guid.CreateVersion7(),
            RegistrationNumber = "CSC/2",
            Email = null
        };

        var withdrawn = eligible with
        {
            StudentId = Guid.CreateVersion7(),
            RegistrationNumber = "CSC/3",
            HasActiveEnrollment = false
        };

        var sender = Substitute.For<ISender>();
        Reply(sender, "CSC/1", AppResponses.Success(eligible));
        Reply(sender, "CSC/2", AppResponses.Success(noEmail));
        Reply(sender, "CSC/3", AppResponses.Success(withdrawn));
        Reply(sender, "NOBODY/9", AppResponses.NotFound<StudentSignInRecord>("Student not found."));
        sender.Send(Arg.Any<IssueStudentSignInCodeCommand>(), Arg.Any<CancellationToken>())
            .Returns(Task.FromResult(AppResponses.Success(StudentSignInChallenges.NewToken())));

        var handler = new RequestStudentCodeHandler(sender, NullLogger<RequestStudentCodeHandler>.Instance);
        var answers = new List<(bool Success, string Message, string Challenge)>();

        foreach (var number in new[] { "CSC/1", "CSC/2", "CSC/3", "NOBODY/9" })
        {
            var response = await handler.Handle(new RequestStudentCodeCommand(number), CancellationToken.None);
            answers.Add((response.IsSuccess, response.Data!.Message, response.Data.ChallengeId));
        }

        Assert.All(answers, answer => Assert.True(answer.Success));
        Assert.Single(answers.Select(answer => answer.Message).Distinct());
        Assert.Equal(StudentSignInChallenges.Instructions, answers[0].Message);
        Assert.Equal(4, answers.Select(answer => answer.Challenge).Distinct().Count());
        Assert.All(answers, answer => Assert.Equal(43, answer.Challenge.Length));

        await sender.Received(1).Send(Arg.Is<IssueStudentSignInCodeCommand>(command => command.StudentId == eligible.StudentId
            && command.Email == "jane@example.test" && command.FullName == "Jane Wanjiru"), Arg.Any<CancellationToken>());

        await sender.Received(1).Send(Arg.Any<IssueStudentSignInCodeCommand>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public void ChallengesAreOpaqueAndOnlyTheirHashIsStored()
    {
        var first = StudentSignInChallenges.NewToken();
        var second = StudentSignInChallenges.NewToken();

        Assert.NotEqual(first, second);
        Assert.DoesNotContain('+', first);
        Assert.DoesNotContain('/', first);
        Assert.Equal(64, StudentSignInChallenges.Hash(first).Length);
        Assert.Equal(StudentSignInChallenges.Hash(first), StudentSignInChallenges.Hash(first));
        Assert.NotEqual(StudentSignInChallenges.Hash(first), StudentSignInChallenges.Hash(second));
    }

    private static void Reply(ISender sender, string registrationNumber, AppResponse<StudentSignInRecord> response)
    {
        sender.Send(Arg.Is<GetStudentForSignInQuery>(query => query.RegistrationNumber == registrationNumber), Arg.Any<CancellationToken>())
            .Returns(Task.FromResult(response));
    }
}
