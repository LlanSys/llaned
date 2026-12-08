using FluentValidation;
using LE.SharedKernel.Features.Reporting.Settings.Dtos;
using LE.SharedKernel.Validation.Validators.Common;

namespace LE.SharedKernel.Validation.Features.Reporting.Validators;

public sealed class SaveWeightingRequestValidator : Validator<SaveWeightingRequest>
{
    public SaveWeightingRequestValidator()
    {
        RuleFor(x => x.Scope).Must(scope => scope is "Workspace" or "Course" or "Offering").WithMessage("Choose what the weights apply to.");
        RuleFor(x => x.TargetId).NotEmpty().When(x => x.Scope != "Workspace").WithMessage("Choose a course.");
        RuleFor(x => x.CatPercent).InclusiveBetween(0, 100).WithMessage("The CAT weight must be between 0 and 100.");
    }
}
