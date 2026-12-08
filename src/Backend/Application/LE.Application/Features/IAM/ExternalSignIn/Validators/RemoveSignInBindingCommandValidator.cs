using FluentValidation;
using LE.Application.Features.IAM.ExternalSignIn.Commands;

namespace LE.Application.Features.IAM.ExternalSignIn.Validators;

public sealed class RemoveSignInBindingCommandValidator : AbstractValidator<RemoveSignInBindingCommand>
{
    public RemoveSignInBindingCommandValidator()
    {
        RuleFor(command => command.BindingId).NotEmpty();
    }
}
