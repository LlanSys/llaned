using FluentValidation;
using LE.SharedKernel.Validation.Features.AcademicRegistry.Rosters.Validators;

namespace LE.Application.Features.AcademicRegistry.Rosters;

public sealed class EnrollStudentCommandValidator : AbstractValidator<EnrollStudentCommand>
{
    public EnrollStudentCommandValidator()
    {
        RuleFor(x => x.OfferingId).NotEmpty();
        RuleFor(x => x.Request).NotNull().SetValidator(new EnrollStudentRequestValidator());
    }
}
