using FluentValidation;

namespace LE.Application.Features.AcademicRegistry.Offerings;

public sealed class ResendLecturerInvitationCommandValidator : AbstractValidator<ResendLecturerInvitationCommand>
{
    public ResendLecturerInvitationCommandValidator()
    {
        RuleFor(x => x.OfferingId).NotEmpty();
        RuleFor(x => x.UserId).NotEmpty().MaximumLength(450);
    }
}
