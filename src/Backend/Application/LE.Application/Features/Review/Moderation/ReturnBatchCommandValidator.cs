using FluentValidation;
using LE.SharedKernel.Validation.Features.Review.Validators;

namespace LE.Application.Features.Review.Moderation;

public sealed class ReturnBatchCommandValidator : AbstractValidator<ReturnBatchCommand>
{
    public ReturnBatchCommandValidator()
    {
        RuleFor(x => x.Request).NotNull().SetValidator(new ReviewCommentRequestValidator());
    }
}
