using FluentValidation;

namespace LE.Application.Features.Submissions.SignIn;

public sealed class RequestStudentCodeCommandValidator : AbstractValidator<RequestStudentCodeCommand>
{
    public RequestStudentCodeCommandValidator()
    {
        RuleFor(x => x.RegistrationNumber).NotEmpty().MaximumLength(64).WithMessage("Enter your registration number.");
    }
}
