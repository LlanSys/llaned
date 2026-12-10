using FluentValidation;
using LE.Application.Features.IAM.Users.Commands;

namespace LE.Application.Features.IAM.Users.Validators;

public sealed class SetRoleForInvitedLecturersCommandValidator : AbstractValidator<SetRoleForInvitedLecturersCommand>
{
    public SetRoleForInvitedLecturersCommandValidator()
    {
        RuleFor(command => command.RoleId).NotEmpty().MaximumLength(450);
    }
}
