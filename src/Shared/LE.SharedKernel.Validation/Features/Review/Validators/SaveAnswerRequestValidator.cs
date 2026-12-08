using FluentValidation;
using LE.SharedKernel.Features.Review.Scripts.Dtos;
using LE.SharedKernel.Validation.Validators.Common;

namespace LE.SharedKernel.Validation.Features.Review.Validators;

public sealed class SaveAnswerRequestValidator : Validator<SaveAnswerRequest>
{
    public SaveAnswerRequestValidator()
    {
        RuleFor(x => x.Mark).GreaterThanOrEqualTo(0m).WithMessage("The mark cannot be below 0.");
        RuleFor(x => x.InternalReason).MaximumLength(500).WithMessage("The reason must be 500 characters or fewer.");
        RuleFor(x => x.StudentComment).MaximumLength(1000).WithMessage("The comment must be 1000 characters or fewer.");
        RuleFor(x => x.RowVersion).NotEmpty().WithMessage("Reload the page and try again.");
    }
}
