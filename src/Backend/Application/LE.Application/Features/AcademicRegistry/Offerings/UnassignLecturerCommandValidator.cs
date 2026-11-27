using FluentValidation;

namespace LE.Application.Features.AcademicRegistry.Offerings;

public sealed class UnassignLecturerCommandValidator : AbstractValidator<UnassignLecturerCommand>
{
    public UnassignLecturerCommandValidator()
    {
        RuleFor(x => x.OfferingId).NotEmpty();
        RuleFor(x => x.UserId).NotEmpty().MaximumLength(450);
    }
}
