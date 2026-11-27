using FluentValidation;
using LE.SharedKernel.Features.AcademicRegistry;
using LE.SharedKernel.Features.AcademicRegistry.Structure.Dtos;
using LE.SharedKernel.Validation.Features.AcademicRegistry.Common;
using LE.SharedKernel.Validation.Validators.Common;

namespace LE.SharedKernel.Validation.Features.AcademicRegistry.Structure.Validators;

public sealed class ProgrammeRequestValidator : Validator<ProgrammeRequest>
{
    public ProgrammeRequestValidator()
    {
        RuleFor(x => x.DepartmentId).NotEmpty().WithMessage("Choose a department.");
        RuleFor(x => x.Code).AcademicCode("Programme code");
        RuleFor(x => x.Name).RequiredText("Programme name", 200);
        RuleFor(x => x.Level).Must(level => AcademicOptions.IsOneOf(AcademicOptions.ProgrammeLevels, level))
            .WithMessage("Choose a supported programme level.");

        RuleFor(x => x.DurationTerms).InclusiveBetween(1, 24).WithMessage("Programme duration must be between 1 and 24 terms.");
    }
}
