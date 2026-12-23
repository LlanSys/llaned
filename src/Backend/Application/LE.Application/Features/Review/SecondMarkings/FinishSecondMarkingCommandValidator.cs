using FluentValidation;
using LE.SharedKernel.Validation.Features.Review.Validators;

namespace LE.Application.Features.Review.SecondMarkings;

public sealed class FinishSecondMarkingCommandValidator : AbstractValidator<FinishSecondMarkingCommand>
{
    public FinishSecondMarkingCommandValidator()
    {
        RuleFor(x => x.Request).NotNull().SetValidator(new ReviewChangeRequestValidator());
    }
}
