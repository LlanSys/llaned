using FluentValidation;
using LE.SharedKernel.Validation.Features.AcademicRegistry.Structure.Validators;

namespace LE.Application.Features.AcademicRegistry.Programmes;

public sealed class UpdateProgrammeCommandValidator : AbstractValidator<UpdateProgrammeCommand>
{
    public UpdateProgrammeCommandValidator()
    {
        RuleFor(x => x.Id).NotEmpty();
        RuleFor(x => x.Request).NotNull().SetValidator(new ProgrammeRequestValidator());
    }
}
