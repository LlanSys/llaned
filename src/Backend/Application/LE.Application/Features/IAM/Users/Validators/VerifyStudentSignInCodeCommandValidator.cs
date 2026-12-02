using FluentValidation;
using LE.Application.Features.IAM.Users.Commands;

namespace LE.Application.Features.IAM.Users.Validators;

public sealed class VerifyStudentSignInCodeCommandValidator : AbstractValidator<VerifyStudentSignInCodeCommand>
{
    public VerifyStudentSignInCodeCommandValidator()
    {
        RuleFor(x => x.Request).NotNull();
        RuleFor(x => x.Request.ChallengeId).NotEmpty().MaximumLength(128).WithMessage("Request a new code.");
        RuleFor(x => x.Request.Code).Matches(@"^\d{6}$").WithMessage("Enter the six-digit code from the email.");
        RuleFor(x => x.Request.DeviceFingerprint).MaximumLength(256);
    }
}
