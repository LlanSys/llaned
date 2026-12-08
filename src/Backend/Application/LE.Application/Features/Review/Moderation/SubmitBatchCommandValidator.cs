using FluentValidation;
using LE.SharedKernel.Validation.Features.Review.Validators;

namespace LE.Application.Features.Review.Moderation;

public sealed class SubmitBatchCommandValidator : AbstractValidator<SubmitBatchCommand>
{
    public SubmitBatchCommandValidator()
    {
        RuleFor(x => x.Request).NotNull().SetValidator(new ReviewChangeRequestValidator());
    }
}
