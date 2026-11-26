using LE.Application.Features.IAM.Users.Commands;
using LE.SharedKernel.Validation.Features.IAM.Users.Validators;
using FluentValidation;

namespace LE.Application.Features.IAM.Users.Validators;

public sealed class AcceptAccountInvitationCommandValidator : AbstractValidator<AcceptAccountInvitationCommand>
{
    public AcceptAccountInvitationCommandValidator() => RuleFor(command => command.Request).NotNull().SetValidator(new AcceptAccountInvitationRequestValidator());
}
