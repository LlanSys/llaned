using FluentValidation;
using LE.SharedKernel.Validation.Features.Review.Validators;

namespace LE.Application.Features.Review.Moderation;

public sealed class ReleaseMarksCommandValidator : AbstractValidator<ReleaseMarksCommand>
{
    public ReleaseMarksCommandValidator()
    {
        RuleFor(x => x.Request).NotNull().SetValidator(new ReviewChangeRequestValidator());
    }
}
