using FluentValidation;
using LE.SharedKernel.Features.AcademicRegistry;
using LE.SharedKernel.Features.AcademicRegistry.Terms.Dtos;
using LE.SharedKernel.Validation.Features.AcademicRegistry.Common;
using LE.SharedKernel.Validation.Validators.Common;

namespace LE.SharedKernel.Validation.Features.AcademicRegistry.Terms.Validators;

public sealed class TermRequestValidator : Validator<TermRequest>
{
    public TermRequestValidator()
    {
        RuleFor(x => x.Name).RequiredText("Term name", 120);
        RuleFor(x => x.Kind).Must(kind => AcademicOptions.IsOneOf(AcademicOptions.TermKinds, kind))
            .WithMessage("Choose a supported term kind.");

        RuleFor(x => x.StartsOn).NotEmpty().WithMessage("Choose a start date.");
        RuleFor(x => x.EndsOn).GreaterThan(x => x.StartsOn).WithMessage("The term must end after it starts.");
    }
}
