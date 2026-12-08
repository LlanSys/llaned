using LE.Application.Features.IAM.Users.Commands;
using FluentValidation;

namespace LE.Application.Features.IAM.Users.Validators;

public sealed class RemovePasskeyCommandValidator : AbstractValidator<RemovePasskeyCommand>
{
    public RemovePasskeyCommandValidator()
    {
        RuleFor(command => command.PasskeyId).NotEmpty();
    }
}
