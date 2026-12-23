using FluentValidation;
using LE.SharedKernel.Validation.Features.Review.Validators;

namespace LE.Application.Features.Review.SecondMarkings;

public sealed class AcceptMarksCommandValidator : AbstractValidator<AcceptMarksCommand>
{
    public AcceptMarksCommandValidator()
    {
        RuleFor(x => x.Request).NotNull().SetValidator(new ReviewChangeRequestValidator());
    }
}
