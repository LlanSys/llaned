using FluentValidation;
using LE.SharedKernel.Features.Review.SecondMarkings.Dtos;
using LE.SharedKernel.Validation.Validators.Common;

namespace LE.SharedKernel.Validation.Features.Review.Validators;

public sealed class SaveSecondMarkRequestValidator : Validator<SaveSecondMarkRequest>
{
    public SaveSecondMarkRequestValidator()
    {
        RuleFor(x => x.Mark).GreaterThanOrEqualTo(0m).WithMessage("The mark cannot be below 0.");
        RuleFor(x => x.Comment).MaximumLength(500).WithMessage("The comment must be 500 characters or fewer.");
        RuleFor(x => x.RowVersion).NotEmpty().WithMessage("Reload the page and try again.");
    }
}
