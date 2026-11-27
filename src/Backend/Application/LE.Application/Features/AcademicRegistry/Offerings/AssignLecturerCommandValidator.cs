using FluentValidation;
using LE.SharedKernel.Validation.Features.AcademicRegistry.Offerings.Validators;

namespace LE.Application.Features.AcademicRegistry.Offerings;

public sealed class AssignLecturerCommandValidator : AbstractValidator<AssignLecturerCommand>
{
    public AssignLecturerCommandValidator()
    {
        RuleFor(x => x.OfferingId).NotEmpty();
        RuleFor(x => x.Request).NotNull().SetValidator(new AssignLecturerRequestValidator());
    }
}
