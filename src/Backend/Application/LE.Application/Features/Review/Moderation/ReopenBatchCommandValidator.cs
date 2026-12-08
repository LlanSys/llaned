using FluentValidation;
using LE.SharedKernel.Validation.Features.Review.Validators;

namespace LE.Application.Features.Review.Moderation;

public sealed class ReopenBatchCommandValidator : AbstractValidator<ReopenBatchCommand>
{
    public ReopenBatchCommandValidator()
    {
        RuleFor(x => x.Request).NotNull().SetValidator(new ReviewCommentRequestValidator());
    }
}
