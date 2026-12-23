using FluentValidation;
using LE.SharedKernel.Features.Review.SecondMarkings.Dtos;
using LE.SharedKernel.Validation.Validators.Common;

namespace LE.SharedKernel.Validation.Features.Review.Validators;

public sealed class PlanSecondMarkingRequestValidator : Validator<PlanSecondMarkingRequest>
{
    public PlanSecondMarkingRequestValidator()
    {
        RuleFor(x => x.Scope).Must(scope => scope is "Off" or "Sample" or "All").WithMessage("Choose which scripts are marked twice.");
        RuleFor(x => x.TolerancePercent).InclusiveBetween(0m, 50m).WithMessage("The allowed difference must be between 0% and 50%.");
        RuleFor(x => x.SecondMarkerId).NotEmpty().When(x => x.Scope != "Off").WithMessage("Choose a second marker.");
        RuleFor(x => x.SecondMarkerId).MaximumLength(128).WithMessage("Choose a second marker.");
        RuleFor(x => x.ThirdMarkerId).MaximumLength(128).WithMessage("Choose a third marker.");
        RuleFor(x => x.RowVersion).NotEmpty().WithMessage("Reload the page and try again.");
    }
}
