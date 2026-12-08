using FluentValidation;
using LE.Application.Features.IAM.ExternalSignIn.Commands;
using LE.SharedKernel.Features.IAM.ExternalSignIn;

namespace LE.Application.Features.IAM.ExternalSignIn.Validators;

public sealed class RequestSignInBindingCommandValidator : AbstractValidator<RequestSignInBindingCommand>
{
    public RequestSignInBindingCommandValidator()
    {
        RuleFor(command => command.Provider).Must(ExternalSignInProviders.IsKnown).WithMessage("Choose Microsoft or Google.");
    }
}
