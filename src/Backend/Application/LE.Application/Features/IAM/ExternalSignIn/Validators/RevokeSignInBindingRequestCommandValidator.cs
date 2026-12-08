using FluentValidation;
using LE.Application.Features.IAM.ExternalSignIn.Commands;

namespace LE.Application.Features.IAM.ExternalSignIn.Validators;

public sealed class RevokeSignInBindingRequestCommandValidator : AbstractValidator<RevokeSignInBindingRequestCommand>
{
    public RevokeSignInBindingRequestCommandValidator()
    {
        RuleFor(command => command.RequestId).NotEmpty();
    }
}
