using FluentValidation;
using LE.Application.Features.IAM.ExternalSignIn.Commands;
using LE.SharedKernel.Features.IAM.ExternalSignIn;

namespace LE.Application.Features.IAM.ExternalSignIn.Validators;

public sealed class CompleteSignInBindingCommandValidator : AbstractValidator<CompleteSignInBindingCommand>
{
    public CompleteSignInBindingCommandValidator()
    {
        RuleFor(command => command.Ticket).NotEmpty().Length(43);
        RuleFor(command => command.Provider).Must(ExternalSignInProviders.IsKnown);
        RuleFor(command => command.DirectoryKey).NotEmpty().MaximumLength(253);
        RuleFor(command => command.DirectoryLabel).MaximumLength(253);
        RuleFor(command => command.ExpectedDirectoryKey).MaximumLength(253);
    }
}
