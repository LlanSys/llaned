using FluentValidation;
using LE.SharedKernel.Features.Review.Common.Dtos;
using LE.SharedKernel.Validation.Validators.Common;

namespace LE.SharedKernel.Validation.Features.Review.Validators;

public sealed class ReviewChangeRequestValidator : Validator<ReviewChangeRequest>
{
    public ReviewChangeRequestValidator()
    {
        RuleFor(x => x.RowVersion).NotEmpty().WithMessage("Reload the page and try again.");
    }
}
