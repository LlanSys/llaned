using FluentValidation;
using LE.SharedKernel.Features.Review.Common.Dtos;
using LE.SharedKernel.Validation.Validators.Common;

namespace LE.SharedKernel.Validation.Features.Review.Validators;

public sealed class ReviewCommentRequestValidator : Validator<ReviewCommentRequest>
{
    public ReviewCommentRequestValidator()
    {
        RuleFor(x => x.Comment).NotEmpty().WithMessage("Say why.").MaximumLength(1000).WithMessage("The comment must be 1000 characters or fewer.");
        RuleFor(x => x.RowVersion).NotEmpty().WithMessage("Reload the page and try again.");
    }
}
