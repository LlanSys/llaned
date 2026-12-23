using FluentValidation;
using LE.SharedKernel.Validation.Features.Review.Validators;

namespace LE.Application.Features.Review.SecondMarkings;

public sealed class PlanSecondMarkingCommandValidator : AbstractValidator<PlanSecondMarkingCommand>
{
    public PlanSecondMarkingCommandValidator()
    {
        RuleFor(x => x.Request).NotNull().SetValidator(new PlanSecondMarkingRequestValidator());
    }
}
