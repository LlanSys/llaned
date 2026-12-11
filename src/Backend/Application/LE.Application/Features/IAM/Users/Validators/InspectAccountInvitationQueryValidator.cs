using FluentValidation;
using LE.Application.Features.IAM.Users.Queries;

namespace LE.Application.Features.IAM.Users.Validators;

public sealed class InspectAccountInvitationQueryValidator : AbstractValidator<InspectAccountInvitationQuery>
{
    public InspectAccountInvitationQueryValidator()
    {
        RuleFor(query => query.UserId).NotEmpty().MaximumLength(450);
        RuleFor(query => query.Token).NotEmpty().MaximumLength(2048);
    }
}
