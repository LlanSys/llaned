using FluentValidation;
using LE.Application.Features.IAM.Users.Commands;

namespace LE.Application.Features.IAM.Users.Validators;

public sealed class CreateInvitedLecturerAccountCommandValidator : AbstractValidator<CreateInvitedLecturerAccountCommand>
{
    public CreateInvitedLecturerAccountCommandValidator()
    {
        RuleFor(command => command.FirstName).NotEmpty().MaximumLength(50);
        RuleFor(command => command.LastName).NotEmpty().MaximumLength(50);
        RuleFor(command => command.Email).NotEmpty().EmailAddress().MaximumLength(256);
    }
}
